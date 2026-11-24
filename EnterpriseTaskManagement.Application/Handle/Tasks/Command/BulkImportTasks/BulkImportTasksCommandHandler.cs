using System.Globalization;
using System.Text;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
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
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;

    public BulkImportTasksCommandHandler(
        IProjectRepository projectRepository,
        IKanbanBoardRepository boardRepository,
        IKanbanColumnRepository columnRepository,
        ITaskItemRepository taskRepository,
        IProjectAccessService projectAccessService,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _boardRepository = boardRepository;
        _columnRepository = columnRepository;
        _taskRepository = taskRepository;
        _projectAccessService = projectAccessService;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<BulkImportResultDto>> Handle(BulkImportTasksCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<BulkImportResultDto>(CommonErrors.Unauthorized);

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure<BulkImportResultDto>(CommonErrors.NotFound);

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(project.Id, currentUserId.Value, cancellationToken);
        if (memberCheck.IsFailure)
            return Result.Failure<BulkImportResultDto>(memberCheck.Error);

        if (project.EndDate.HasValue && project.EndDate.Value < DateTime.UtcNow)
        {
            return Result.Failure<BulkImportResultDto>(
                new Error("Task.ProjectExpired", $"Dự án đã quá hạn kết thúc vào ngày {project.EndDate.Value:dd/MM/yyyy}. Không thể import công việc mới."));
        }

        var boards = await _boardRepository.GetByProjectIdAsync(project.Id, cancellationToken);
        var defaultBoard = boards.FirstOrDefault();
        if (defaultBoard is null)
            return Result.Failure<BulkImportResultDto>(new Error("Board.NotFound", "Không tìm thấy bảng Kanban nào trong dự án này."));

        var columns = await _columnRepository.GetByBoardIdAsync(defaultBoard.Id, cancellationToken);
        var targetColumn = columns.FirstOrDefault(c => c.ColumnType == ColumnType.Todo) ?? columns.FirstOrDefault();
        if (targetColumn is null)
            return Result.Failure<BulkImportResultDto>(new Error("Column.NotFound", "Không tìm thấy cột công việc nào trong bảng Kanban."));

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
            return Result.Success(new BulkImportResultDto(0, 0, 0, new List<BulkImportErrorDto>
            {
                new(1, "FILE_EMPTY", "Tệp rỗng hoặc không chứa dữ liệu công việc sau dòng tiêu đề.")
            }));
        }

        var errors = new List<BulkImportErrorDto>();
        int successCount = 0;
        int totalRows = lines.Count - 1;
        var today = DateTime.UtcNow.Date;

        var currentPosition = await _taskRepository.GetNextPositionAsync(targetColumn.Id, cancellationToken);

        // Chuẩn hóa và lấy danh sách tiêu đề công việc đã tồn tại trong dự án để chống trùng lặp
        var existingTitlesInDb = await _taskRepository.GetTitlesByProjectIdAsync(project.Id, cancellationToken);
        var existingTitlesSet = new HashSet<string>(
            existingTitlesInDb.Select(t => t.Trim()),
            StringComparer.OrdinalIgnoreCase);

        var seenTitlesInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < lines.Count; i++)
        {
            int rowNumber = i + 1;
            var parts = ParseCsvLine(lines[i]);
            if (parts.Count < 1 || string.IsNullOrWhiteSpace(parts[0]))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, lines[i], "Tiêu đề công việc không được để trống."));
                continue;
            }

            var title = parts[0].Trim();

            // Kiểm tra trùng lặp trong cùng file CSV
            if (seenTitlesInFile.Contains(title))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, $"Công việc '{title}' bị trùng lặp trong file CSV."));
                continue;
            }

            // Kiểm tra trùng lặp với công việc đã có trong dự án
            if (existingTitlesSet.Contains(title))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, $"Công việc '{title}' đã tồn tại trong dự án."));
                continue;
            }

            seenTitlesInFile.Add(title);
            var description = parts.Count > 1 ? parts[1].Trim() : string.Empty;
            
            // Priority
            var priority = TaskPriority.Medium;
            if (parts.Count > 2 && !string.IsNullOrWhiteSpace(parts[2]))
            {
                var pStr = parts[2].Trim().ToLowerInvariant();
                if (pStr.Contains("thấp") || pStr == "1" || pStr == "low") priority = TaskPriority.Low;
                else if (pStr.Contains("cao") || pStr == "3" || pStr == "high" || pStr.Contains("khẩn") || pStr == "4" || pStr == "critical") priority = TaskPriority.High;
            }

            // Dates
            DateTime? startDate = null;
            if (parts.Count > 3 && !string.IsNullOrWhiteSpace(parts[3]))
            {
                if (DateTime.TryParse(parts[3].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var sd) ||
                    DateTime.TryParseExact(parts[3].Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out sd) ||
                    DateTime.TryParseExact(parts[3].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out sd))
                {
                    startDate = DateTime.SpecifyKind(sd.Date, DateTimeKind.Utc);
                }
            }

            DateTime? dueDate = null;
            if (parts.Count > 4 && !string.IsNullOrWhiteSpace(parts[4]))
            {
                if (DateTime.TryParse(parts[4].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var dd) ||
                    DateTime.TryParseExact(parts[4].Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out dd) ||
                    DateTime.TryParseExact(parts[4].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dd))
                {
                    dueDate = DateTime.SpecifyKind(dd.Date, DateTimeKind.Utc);
                }
            }

            // Enterprise Timeframe Validation
            if (startDate.HasValue && dueDate.HasValue && dueDate.Value < startDate.Value)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, "Hạn chót công việc không thể nhỏ hơn ngày bắt đầu."));
                continue;
            }

            if (startDate.HasValue && startDate.Value.Date < project.StartDate.Date)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, $"Ngày bắt đầu ({startDate.Value:dd/MM/yyyy}) không thể sớm hơn ngày bắt đầu của dự án ({project.StartDate:dd/MM/yyyy})."));
                continue;
            }

            if (dueDate.HasValue && project.EndDate.HasValue && dueDate.Value.Date > project.EndDate.Value.Date)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, $"Hạn chót ({dueDate.Value:dd/MM/yyyy}) không được vượt quá ngày kết thúc của dự án ({project.EndDate.Value:dd/MM/yyyy})."));
                continue;
            }

            if (dueDate.HasValue && dueDate.Value.Date < today)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, title, "Hạn chót công việc không thể ở trong quá khứ."));
                continue;
            }

            // Story point & Estimate hour
            int storyPoint = 0;
            if (parts.Count > 5 && int.TryParse(parts[5].Trim(), out var sp) && sp >= 0)
                storyPoint = sp;

            decimal estimateHour = 0;
            if (parts.Count > 6 && decimal.TryParse(parts[6].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var eh) && eh >= 0)
                estimateHour = eh;

            // Create TaskItem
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
                errors.Add(new BulkImportErrorDto(rowNumber, title, taskResult.Error.Description));
                continue;
            }

            var task = taskResult.Value!;
            task.SetPosition(currentPosition++);
            if (storyPoint > 0) task.SetStoryPoint(storyPoint);

            await _taskRepository.AddAsync(task, cancellationToken);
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
        }

        return Result.Success(new BulkImportResultDto(
            totalRows,
            successCount,
            errors.Count,
            errors
        ));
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
