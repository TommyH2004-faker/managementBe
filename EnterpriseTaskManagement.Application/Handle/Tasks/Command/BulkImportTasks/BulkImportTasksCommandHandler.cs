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

public sealed record BulkImportTasksCommand(
    Guid ProjectId,
    Stream FileStream,
    string? FileName = null,
    Guid? BoardId = null) : IRequest<Result<BulkImportResultDto>>;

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
    private readonly IColumnConcurrencyGuard? _concurrencyGuard;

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
        IPublisher publisher,
        IColumnConcurrencyGuard? concurrencyGuard = null)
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
        _concurrencyGuard = concurrencyGuard;
    }

    public async Task<Result<BulkImportResultDto>> Handle(BulkImportTasksCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<BulkImportResultDto>(CommonErrors.Unauthorized);

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure<BulkImportResultDto>(ProjectErrors.ProjectNotFound);

        var isAdminOrManager = _currentUser.IsAdmin ||
                               await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId.Value, cancellationToken);
        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.CreateOrImportTask, isAdminOrManager);
        if (guardResult.IsFailure)
            return Result.Failure<BulkImportResultDto>(guardResult.Error);

        var warnings = new List<string>(ProjectGuard.GetWarnings(project, ProjectOperation.CreateOrImportTask));

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(project.Id, currentUserId.Value, cancellationToken);
        if (memberCheck.IsFailure)
            return Result.Failure<BulkImportResultDto>(memberCheck.Error);

        var boards = await _boardRepository.GetByProjectIdAsync(project.Id, cancellationToken);
        var defaultBoard = request.BoardId.HasValue
            ? boards.FirstOrDefault(b => b.Id == request.BoardId.Value)
            : boards.FirstOrDefault();
        if (defaultBoard is null)
            return Result.Failure<BulkImportResultDto>(new Error("Board.NotFound", "Không tìm thấy bảng Kanban hợp lệ trong dự án này.", ErrorType.NotFound));

        var columns = await _columnRepository.GetByBoardIdAsync(defaultBoard.Id, cancellationToken);
        var targetColumn = columns.FirstOrDefault(c => c.ColumnType == ColumnType.Todo);
        if (targetColumn is null)
            return Result.Failure<BulkImportResultDto>(new Error(
                "BulkImport.TodoColumnRequired",
                "Không thể nhập công việc vì bảng Kanban chưa có cột Cần làm (Todo).",
                ErrorType.Validation));

        var mappedStatusResult = TaskStatusMapper.FromColumnType(targetColumn.ColumnType);
        if (mappedStatusResult.IsFailure)
            return Result.Failure<BulkImportResultDto>(mappedStatusResult.Error);

        var readResult = await TabularImportReader.ReadRowsAsync(
            request.FileStream,
            request.FileName,
            cancellationToken);

        if (!readResult.IsSuccess)
        {
            return Result.Failure<BulkImportResultDto>(new Error(
                readResult.ErrorCode ?? "BulkImport.ReadFailed",
                readResult.ErrorMessage ?? "Không thể đọc tệp dữ liệu tải lên.",
                ErrorType.Validation));
        }

        var rows = readResult.Rows;
        if (rows.Count <= 1)
        {
            return Result.Success(new BulkImportResultDto(0, 0, 1, new List<BulkImportErrorDto>
            {
                new(1, "FILE_EMPTY", "Tệp rỗng hoặc không chứa dữ liệu công việc sau dòng tiêu đề.", "BulkImport.EmptyFile")
            }));
        }

        async Task<Result<BulkImportResultDto>> ExecuteImportInsideLockAsync(CancellationToken ct)
        {
            var localWarnings = new List<string>(warnings);
            var errors = new List<BulkImportErrorDto>();
            int successCount = 0;
            int totalRows = rows.Count - 1;

            var lockedColumn = await _columnRepository.GetByIdAsync(targetColumn.Id, ct) ?? targetColumn;
            var currentPosition = await _taskRepository.GetNextPositionAsync(lockedColumn.Id, ct);
            var existingCountInColumn = await _taskRepository.CountTasksInColumnExcludingAsync(lockedColumn.Id, null, ct);
            var runningCountInColumn = existingCountInColumn;

            // Chuẩn hóa danh sách tiêu đề công việc đã tồn tại để chống trùng
            var existingTitlesInDb = await _taskRepository.GetTitlesByProjectIdAsync(project.Id, ct);
            var existingTitlesSet = new HashSet<string>(existingTitlesInDb.Select(t => t.Trim()), StringComparer.OrdinalIgnoreCase);
            var seenTitlesInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 1; i < rows.Count; i++)
            {
                int rowNumber = i + 1;
                var parts = rows[i];
                if (parts.Count < 1 || string.IsNullOrWhiteSpace(parts[0]))
                {
                    var rawRow = string.Join(", ", parts);
                    errors.Add(new BulkImportErrorDto(rowNumber, rawRow, "Tiêu đề công việc không được để trống.", "Task.TitleRequired"));
                    continue;
                }

                var title = parts[0].Trim();

                if (seenTitlesInFile.Contains(title))
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, title, $"Công việc '{title}' bị trùng lặp trong tệp tải lên.", "Task.DuplicateInFile"));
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
                    if (TryParseImportDate(parts[3], out var sd))
                    {
                        startDate = sd;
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
                    if (TryParseImportDate(parts[4], out var dd))
                    {
                        dueDate = dd;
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
                    cancellationToken: ct);
                if (scheduleResult.IsFailure)
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, title, scheduleResult.Error.Description, scheduleResult.Error.Code));
                    continue;
                }
                if (scheduleResult.Value is { Count: > 0 })
                {
                    foreach (var w in scheduleResult.Value)
                    {
                        if (!localWarnings.Contains(w, StringComparer.Ordinal))
                            localWarnings.Add(w);
                    }
                }

                // Kiểm tra WIP Limit cộng dồn trong khóa cột
                var wipCheck = _wipLimitChecker.EnsureWithinLimit(lockedColumn, runningCountInColumn + 1);
                if (wipCheck.IsFailure)
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, title, wipCheck.Error.Description, wipCheck.Error.Code));
                    continue;
                }

                var taskResult = TaskItem.Create(
                    project.Id,
                    defaultBoard.Id,
                    lockedColumn.Id,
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

                await _taskRepository.AddAsync(task, ct);
                seenTitlesInFile.Add(title);
                runningCountInColumn++;
                successCount++;
            }

            if (successCount > 0)
            {
                await _audit.RecordAsync(
                    AuditModule.ProjectManagement,
                    AuditEntityType.Project,
                    project.Id,
                    AuditAction.Create,
                    $"Import hàng loạt công việc: Thành công {successCount}/{totalRows} công việc vào dự án '{project.Name}'.",
                    cancellationToken: ct);

                await _activity.RecordAsync(
                    ActivityType.ProjectUpdated,
                    project.Id,
                    $"Đã import thành công {successCount} công việc vào dự án",
                    cancellationToken: ct);

                await _unitOfWork.SaveChangesAsync(ct);
            }

            return Result.Success(new BulkImportResultDto(
                totalRows,
                successCount,
                errors.Count,
                errors,
                localWarnings));
        }

        var importResult = _concurrencyGuard is not null
            ? await _concurrencyGuard.ExecuteWithColumnLocksAsync(
                new[] { targetColumn.Id },
                ExecuteImportInsideLockAsync,
                cancellationToken)
            : await ExecuteImportInsideLockAsync(cancellationToken);

        if (importResult.IsFailure)
            return importResult;

        if (importResult.Value!.SuccessCount > 0)
        {
            // Bắn 1 thông báo tổng hợp TASK_IMPORTED SAU KHI transaction đã commit
            await _publisher.Publish(
                new TasksBulkImportedEvent(
                    project.Id,
                    defaultBoard.Id,
                    project.Name,
                    currentUserId.Value,
                    project.ManagerId,
                    importResult.Value.SuccessCount),
                cancellationToken);
        }

        return importResult;
    }

    private static bool TryParseImportDate(string rawValue, out DateTime utcDate)
    {
        var trimmed = rawValue.Trim();
        if (DateTime.TryParseExact(trimmed, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ||
            DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
        {
            utcDate = DateTime.SpecifyKind(parsed.Date, DateTimeKind.Utc);
            return true;
        }

        // Hỗ trợ ô ngày tháng lưu dạng Excel serial number (OADate)
        if (double.TryParse(trimmed, NumberStyles.Any, CultureInfo.InvariantCulture, out var oaDate) &&
            oaDate >= 20000 && oaDate <= 100000)
        {
            utcDate = DateTime.SpecifyKind(DateTime.FromOADate(oaDate).Date, DateTimeKind.Utc);
            return true;
        }

        utcDate = default;
        return false;
    }
}
