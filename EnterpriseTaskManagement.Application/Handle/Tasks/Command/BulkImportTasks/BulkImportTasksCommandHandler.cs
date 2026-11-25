using System.Globalization;
using System.Text;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.BulkImportTasks;

public sealed record BulkImportTasksCommand(Guid ProjectId, Stream FileStream) : IRequest<Result<BulkImportResultDto>>;

public sealed class BulkImportTasksCommandHandler : IRequestHandler<BulkImportTasksCommand, Result<BulkImportResultDto>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IKanbanBoardRepository _boardRepository;
    private readonly IKanbanColumnRepository _columnRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ITaskScheduleValidator _scheduleValidator;
    private readonly IWipLimitChecker _wipLimitChecker;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPublisher _publisher;

    public BulkImportTasksCommandHandler(
        IProjectRepository projectRepository,
        IKanbanBoardRepository boardRepository,
        IKanbanColumnRepository columnRepository,
        ITaskItemRepository taskRepository,
        IProjectAccessService projectAccessService,
        ITaskScheduleValidator scheduleValidator,
        IWipLimitChecker wipLimitChecker,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        IPublisher publisher)
    {
        _projectRepository = projectRepository;
        _boardRepository = boardRepository;
        _columnRepository = columnRepository;
        _taskRepository = taskRepository;
        _projectAccessService = projectAccessService;
        _scheduleValidator = scheduleValidator;
        _wipLimitChecker = wipLimitChecker;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _publisher = publisher;
    }

    public async Task<Result<BulkImportResultDto>> Handle(BulkImportTasksCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<BulkImportResultDto>(CommonErrors.Unauthorized);

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure<BulkImportResultDto>(ProjectErrors.ProjectNotFound);

        var isAdminOrManager = _currentUser.IsAdmin || project.ManagerId == currentUserId.Value;
        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.CreateOrImportTask, isAdminOrManager);
        if (guardResult.IsFailure)
            return Result.Failure<BulkImportResultDto>(guardResult.Error);

        var projectWarnings = ProjectGuard.GetWarnings(project, ProjectOperation.CreateOrImportTask);

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(project.Id, currentUserId.Value, cancellationToken);
        if (memberCheck.IsFailure)
            return Result.Failure<BulkImportResultDto>(memberCheck.Error);

        var boards = await _boardRepository.GetByProjectIdAsync(project.Id, cancellationToken);
        var defaultBoard = boards.FirstOrDefault();
        if (defaultBoard is null)
            return Result.Failure<BulkImportResultDto>(new Error("Board.NotFound", "Không tìm thấy bảng Kanban nào trong dự án này.", ErrorType.NotFound));

        var columns = await _columnRepository.GetByBoardIdAsync(defaultBoard.Id, cancellationToken);
        var targetColumn = columns.FirstOrDefault(c => c.ColumnType == ColumnType.Todo) ?? columns.FirstOrDefault();
        if (targetColumn is null)
            return Result.Failure<BulkImportResultDto>(new Error("Column.NotFound", "Không tìm thấy cột công việc nào trong bảng Kanban.", ErrorType.NotFound));

        var mappedStatusResult = TaskStatusMapper.FromColumnType(targetColumn.ColumnType);
        if (mappedStatusResult.IsFailure)
            return Result.Failure<BulkImportResultDto>(mappedStatusResult.Error);

        using var reader = new StreamReader(request.FileStream, Encoding.UTF8);
        var lines = new List<string>();
        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(line))
                lines.Add(line.Trim());
        }

        if (lines.Count <= 1)
        {
            return Result.Success(new BulkImportResultDto(0, 0, 1, new List<BulkImportErrorDto>
            {
                new(1, "FILE_EMPTY", "Tệp rỗng hoặc không chứa dữ liệu công việc sau dòng tiêu đề.", "BulkImport.EmptyFile")
            }));
        }

        var errors = new List<BulkImportErrorDto>();
        int successCount = 0;
        int totalRows = lines.Count - 1;
        var assignedCountByUserId = new Dictionary<Guid, int>();

        var currentPosition = await _taskRepository.GetNextPositionAsync(targetColumn.Id, cancellationToken);
        var existingCountInColumn = await _taskRepository.CountTasksInColumnExcludingAsync(targetColumn.Id, null, cancellationToken);
        var runningCountInColumn = existingCountInColumn;

        // Chuẩn hóa danh sách tiêu đề công việc đã tồn tại để chống trùng
        var existingTitlesInDb = await _taskRepository.GetTitlesByProjectIdAsync(project.Id, cancellationToken);
        var existingTitlesSet = new HashSet<string>(existingTitlesInDb.Select(t => t.Trim()), StringComparer.OrdinalIgnoreCase);
        var seenTitlesInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Nạp bản đồ email thành viên dự án (hỗ trợ cột tùy chọn thứ 8: AssigneeEmail)
        var members = await _projectRepository.GetMembersByProjectIdAsync(project.Id, cancellationToken);
        var memberEmailToUserId = members
            .Where(m => m.IsActive && m.User?.Email is not null && !string.IsNullOrWhiteSpace(m.User.Email.Value))
            .GroupBy(m => m.User.Email.Value.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().EmployeeId, StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < lines.Count; i++)
        {
            int rowNumber = i + 1;
            var parts = ParseCsvLine(lines[i]);
            if (parts.Count < 1 || string.IsNullOrWhiteSpace(parts[0]))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, lines[i], "Tiêu đề công việc không được để trống.", "Task.TitleRequired"));
                continue;
            }

            var title = parts[0].Trim();

            if (seenTitlesInFile.Contains(title))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, $"Công việc '{title}' bị trùng lặp trong file CSV.", "Task.DuplicateInFile"));
                continue;
            }

            if (existingTitlesSet.Contains(title))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, $"Công việc '{title}' đã tồn tại trong dự án.", "Task.DuplicateInProject"));
                continue;
            }

            var description = parts.Count > 1 ? parts[1].Trim() : string.Empty;

            var priority = TaskPriority.Medium;
            if (parts.Count > 2 && !string.IsNullOrWhiteSpace(parts[2]))
            {
                var pStr = parts[2].Trim().ToLowerInvariant();
                if (pStr.Contains("thấp") || pStr == "1" || pStr == "low") priority = TaskPriority.Low;
                else if (pStr.Contains("cao") || pStr == "3" || pStr == "high" || pStr.Contains("khẩn") || pStr == "4" || pStr == "critical" || pStr == "urgent") priority = TaskPriority.High;
            }

            DateTime? startDate = null;
            if (parts.Count > 3 && !string.IsNullOrWhiteSpace(parts[3]))
            {
                if (DateTime.TryParseExact(parts[3].Trim(), new[] { "dd/MM/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var sd) ||
                    DateTime.TryParse(parts[3].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out sd))
                {
                    startDate = DateTime.SpecifyKind(sd.Date, DateTimeKind.Utc);
                }
                else
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, title, $"Định dạng ngày bắt đầu '{parts[3].Trim()}' không hợp lệ.", "Task.InvalidStartDate"));
                    continue;
                }
            }

            DateTime? dueDate = null;
            if (parts.Count > 4 && !string.IsNullOrWhiteSpace(parts[4]))
            {
                if (DateTime.TryParseExact(parts[4].Trim(), new[] { "dd/MM/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dd) ||
                    DateTime.TryParse(parts[4].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out dd))
                {
                    dueDate = DateTime.SpecifyKind(dd.Date, DateTimeKind.Utc);
                }
                else
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, title, $"Định dạng hạn chót '{parts[4].Trim()}' không hợp lệ.", "Task.InvalidDueDate"));
                    continue;
                }
            }

            // Dùng chung TaskScheduleValidator với CreateTask
            var scheduleResult = await _scheduleValidator.ValidateTaskScheduleAsync(
                project,
                startDate,
                dueDate,
                rejectPastDueDate: true,
                currentTaskId: null,
                parentTaskId: null,
                cancellationToken: cancellationToken);
            if (scheduleResult.IsFailure)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, scheduleResult.Error.Description, scheduleResult.Error.Code));
                continue;
            }

            int storyPoint = 0;
            if (parts.Count > 5 && int.TryParse(parts[5].Trim(), out var sp) && sp >= 0)
                storyPoint = sp;

            decimal estimateHour = 0;
            if (parts.Count > 6 && decimal.TryParse(parts[6].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var eh) && eh >= 0)
                estimateHour = eh;

            // Cột tùy chọn thứ 8: AssigneeEmail (phân tách bằng | nếu nhiều người)
            var rowAssigneeIds = new List<Guid>();
            if (parts.Count > 7 && !string.IsNullOrWhiteSpace(parts[7]))
            {
                var emails = parts[7].Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var invalidEmail = false;
                foreach (var email in emails)
                {
                    if (memberEmailToUserId.TryGetValue(email, out var userId))
                    {
                        rowAssigneeIds.Add(userId);
                    }
                    else
                    {
                        errors.Add(new BulkImportErrorDto(rowNumber, title, $"Email '{email}' không thuộc thành viên hợp lệ của dự án.", "Task.InvalidAssignee"));
                        invalidEmail = true;
                        break;
                    }
                }
                if (invalidEmail)
                    continue;
            }

            // Kiểm tra WIP Limit cộng dồn SAU khi dòng đã vượt qua kiểm tra tiêu đề, trùng, ngày, lịch và người thực hiện
            var wipCheck = _wipLimitChecker.EnsureWithinLimit(targetColumn, runningCountInColumn + 1);
            if (wipCheck.IsFailure)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, wipCheck.Error.Description, wipCheck.Error.Code));
                continue;
            }

            var taskResult = TaskItem.Create(
                project.Id,
                defaultBoard.Id,
                targetColumn.Id,
                title,
                description,
                TaskType.Task,
                priority,
                currentUserId.Value,
                startDate,
                dueDate);

            if (taskResult.IsFailure)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, taskResult.Error.Description, taskResult.Error.Code));
                continue;
            }

            var task = taskResult.Value!;
            task.ChangeStatus(mappedStatusResult.Value);
            task.SetPosition(currentPosition++);
            if (storyPoint > 0) task.SetStoryPoint(storyPoint);
            if (estimateHour > 0) task.Estimate(estimateHour);

            foreach (var assigneeId in rowAssigneeIds.Distinct())
            {
                task.AddAssignee(assigneeId, currentUserId.Value);
                assignedCountByUserId[assigneeId] = assignedCountByUserId.GetValueOrDefault(assigneeId) + 1;
            }

            await _taskRepository.AddAsync(task, cancellationToken);
            seenTitlesInFile.Add(title);
            runningCountInColumn++;
            successCount++;
        }

        if (successCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _audit.RecordAsync(
                AuditModule.ProjectManagement,
                AuditEntityType.Project,
                project.Id,
                AuditAction.Create,
                $"Import hàng loạt công việc: Thành công {successCount}/{totalRows} công việc vào dự án '{project.Name}'.",
                cancellationToken: cancellationToken);

            await _activity.RecordAsync(
                ActivityType.ProjectUpdated,
                project.Id,
                $"Đã import thành công {successCount} công việc vào dự án",
                cancellationToken: cancellationToken);

            // Bắn thông báo gộp TASK_IMPORTED (1 thông báo/assignee + 1 cho PM nếu khác actor)
            await _publisher.Publish(
                new TasksBulkImportedEvent(
                    project.Id,
                    defaultBoard.Id,
                    project.Name,
                    currentUserId.Value,
                    project.ManagerId,
                    successCount,
                    assignedCountByUserId),
                cancellationToken);
        }

        return Result.Success(new BulkImportResultDto(
            totalRows,
            successCount,
            errors.Count,
            errors,
            projectWarnings));
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        bool inQuotes = false;
        var current = new StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '\"')
            {
                inQuotes = !inQuotes;
            }
            else if ((c == ',' || c == ';') && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        result.Add(current.ToString());
        return result;
    }
}
