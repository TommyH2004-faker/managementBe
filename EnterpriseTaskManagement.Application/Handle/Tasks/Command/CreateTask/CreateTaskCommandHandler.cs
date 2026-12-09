using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskAssignEvent;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;

public sealed class CreateTaskCommandHandler
    : IRequestHandler<CreateTaskCommand, Result<TaskCard>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ITaskScheduleValidator _scheduleValidator;
    private readonly IWipLimitChecker _wipLimitChecker;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IKanbanBoardRepository _boardRepository;
    private readonly IKanbanColumnRepository _columnRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;
    private readonly ILogger<CreateTaskCommandHandler> _logger;
    private readonly ILabelRepository? _labelRepository;

    public CreateTaskCommandHandler(
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        ITaskScheduleValidator scheduleValidator,
        IWipLimitChecker wipLimitChecker,
        IKanbanBoardRepository boardRepository,
        IKanbanColumnRepository columnRepository,
        ITaskItemRepository taskRepository,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IActivityTrail activity,
        ILogger<CreateTaskCommandHandler> logger,
        ICurrentUser currentUser,
        IPublisher publisher,
        ILabelRepository? labelRepository = null)
    {
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _scheduleValidator = scheduleValidator;
        _wipLimitChecker = wipLimitChecker;
        _boardRepository = boardRepository;
        _columnRepository = columnRepository;
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _publisher = publisher;
        _audit = audit;
        _activity = activity;
        _logger = logger;
        _labelRepository = labelRepository;
    }

    public async Task<Result<TaskCard>> Handle(
        CreateTaskCommand request,
        CancellationToken cancellationToken)
    {
        // =========================================================
        // 1. Lấy ReporterId từ JWT
        // =========================================================

        if (_currentUser.UserId is not Guid reporterId ||
            reporterId == Guid.Empty)
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Unauthorized);
        }

        // =========================================================
        // 2. Kiểm tra Project
        // =========================================================

        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null)
        {
            return Result.Failure<TaskCard>(
                ProjectErrors.ProjectNotFound);
        }

        // =========================================================
        // 2.1. ProjectGuard + Kiểm tra người gọi phải là thành viên, PM hoặc Admin
        // =========================================================

        var isAdminOrManager = _currentUser.IsAdmin ||
                               await _projectAccessService.IsProjectManagerAsync(project.Id, reporterId, cancellationToken);
        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.CreateOrImportTask, isAdminOrManager);
        if (guardResult.IsFailure)
        {
            return Result.Failure<TaskCard>(guardResult.Error);
        }

        var warnings = new List<string>(ProjectGuard.GetWarnings(project, ProjectOperation.CreateOrImportTask));

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(
            project.Id,
            reporterId,
            cancellationToken);
        if (memberCheck.IsFailure)
        {
            return Result.Failure<TaskCard>(memberCheck.Error);
        }

        // =========================================================
        // 3. Kiểm tra Board thuộc Project
        // =========================================================

        if (!await _boardRepository.ExistsInProjectAsync(
                request.BoardId,
                request.ProjectId,
                cancellationToken))
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Validation);
        }

        // =========================================================
        // 4. Kiểm tra Column thuộc Board & Map Status qua TaskStatusMapper
        // =========================================================

        var column = await _columnRepository.GetByIdAsync(
            request.ColumnId,
            cancellationToken);

        if (column is null ||
            column.BoardId != request.BoardId)
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Validation);
        }

        var mappedStatusResult = TaskStatusMapper.FromColumnType(column.ColumnType);
        if (mappedStatusResult.IsFailure)
        {
            return Result.Failure<TaskCard>(mappedStatusResult.Error);
        }
        var status = mappedStatusResult.Value;

        // Không cho phép tạo task mới trực tiếp vào cột Done (phải qua quy trình Review -> Done)
        if (status == Domain.Enums.TaskManagementEnum.TaskStatus.Done)
        {
            return Result.Failure<TaskCard>(new Error(
                "Task.CannotCreateDirectlyInDone",
                "Không thể tạo công việc trực tiếp ở cột Hoàn thành (Done). Công việc phải đi qua bước Kiểm duyệt (Review).",
                ErrorType.Validation));
        }

        // Khi dự án đang ở giai đoạn Lên kế hoạch (Planning), chỉ cho phép tạo đầu việc chuẩn bị ở cột Todo (Cần làm)
        if (project.Status == Domain.Enums.ProjectManagementEnum.ProjectStatus.Planning &&
            status != Domain.Enums.TaskManagementEnum.TaskStatus.Todo)
        {
            return Result.Failure<TaskCard>(new Error(
                "Project.PlanningOnlyTodoAllowed",
                "Dự án đang ở giai đoạn Lên kế hoạch (Planning). Chỉ được phép tạo công việc chuẩn bị ở cột Cần làm (Todo); Quản lý dự án vui lòng kích hoạt dự án trước khi thực thi.",
                ErrorType.Validation));
        }

        // =========================================================
        // 5. Kiểm tra WIP Limit (qua WipLimitChecker dùng chung)
        // =========================================================

        var wipResult = await _wipLimitChecker.EnsureCanAddAsync(
            column,
            additionalCount: 1,
            excludeTaskId: null,
            cancellationToken: cancellationToken);
        if (wipResult.IsFailure)
        {
            return Result.Failure<TaskCard>(wipResult.Error);
        }

        // =========================================================
        // 6. Validate thời gian & Subtask (qua TaskScheduleValidator dùng chung)
        // =========================================================

        var scheduleValidation = await _scheduleValidator.ValidateTaskScheduleAsync(
            project,
            request.StartDate,
            request.DueDate,
            rejectPastDueDate: true,
            currentTaskId: null,
            parentTaskId: request.ParentTaskId,
            cancellationToken: cancellationToken);
        if (scheduleValidation.IsFailure)
        {
            return Result.Failure<TaskCard>(scheduleValidation.Error);
        }
        if (scheduleValidation.Value is { Count: > 0 })
        {
            warnings.AddRange(scheduleValidation.Value);
        }

        // =========================================================
        // 7. Validate Story Point & Estimate Hour
        // =========================================================

        if (request.StoryPoint < 0)
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Validation);
        }

        if (request.EstimateHour < 0)
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Validation);
        }

        // =========================================================
        // 8. Lấy Position tiếp theo
        // =========================================================

        var position =
            await _taskRepository.GetNextPositionAsync(
                request.ColumnId,
                cancellationToken);

        // =========================================================
        // 11.5. FIX: Ép kiểu DateTime sang UTC cho PostgreSQL
        // =========================================================

        DateTime? startDateUtc = request.StartDate.HasValue 
            ? DateTime.SpecifyKind(request.StartDate.Value, DateTimeKind.Utc) 
            : null;

        DateTime? dueDateUtc = request.DueDate.HasValue 
            ? DateTime.SpecifyKind(request.DueDate.Value, DateTimeKind.Utc) 
            : null;

        // =========================================================
        // 12. Tạo Task
        // =========================================================

        var taskResult = TaskItem.Create(
            request.ProjectId,
            request.BoardId,
            request.ColumnId,
            request.Title,
            request.Description,
            request.TaskType,
            request.Priority,
            reporterId,
            startDateUtc,
            dueDateUtc);

        if (taskResult.IsFailure)
        {
            return Result.Failure<TaskCard>(
                taskResult.Error);
        }

        var task = taskResult.Value!;

        if (request.ParentTaskId.HasValue && request.ParentTaskId.Value != Guid.Empty)
        {
            var parentResult = task.SetParent(request.ParentTaskId.Value);
            if (parentResult.IsFailure)
                return Result.Failure<TaskCard>(parentResult.Error);
        }

        // =========================================================
        // 13. DEBUG
        // =========================================================

        _logger.LogInformation(
            "[CREATE TASK] ReporterId = {ReporterId}",
            reporterId);

        // =========================================================
        // 14. Set Story Point
        // =========================================================

        var storyPointResult =
            task.SetStoryPoint(request.StoryPoint);

        if (storyPointResult.IsFailure)
        {
            return Result.Failure<TaskCard>(
                storyPointResult.Error);
        }

        // =========================================================
        // 15. Set Estimate Hour
        // =========================================================

        var estimateResult =
            task.Estimate(request.EstimateHour);

        if (estimateResult.IsFailure)
        {
            return Result.Failure<TaskCard>(
                estimateResult.Error);
        }

        // =========================================================
        // 16. Set Position
        // =========================================================

        var positionResult =
            task.SetPosition(position);

        if (positionResult.IsFailure)
        {
            return Result.Failure<TaskCard>(
                positionResult.Error);
        }

        // =========================================================
        // 17. Set Status
        // =========================================================

        var statusResult =
            task.ChangeStatus(status);

        if (statusResult.IsFailure)
        {
            return Result.Failure<TaskCard>(
                statusResult.Error);
        }
        // =========================================================
        // 18. Add Assignees (kiểm tra thành viên dự án giống AssignTask)
        // =========================================================

        foreach (var employeeId in (request.AssigneeIds ?? Array.Empty<Guid>()).Where(id => id != Guid.Empty).Distinct())
        {
            var isMember = await _projectAccessService.IsMemberOrManagerAsync(
                request.ProjectId,
                employeeId,
                cancellationToken);
            if (!isMember)
            {
                return Result.Failure<TaskCard>(new Error(
                    "Task.InvalidAssignee",
                    "Người thực hiện được gán phải là thành viên hợp lệ của dự án.",
                    ErrorType.Validation));
            }

            var assigneeResult = task.AddAssignee(
                employeeId,
                reporterId);

            if (assigneeResult.IsFailure)
            {
                return Result.Failure<TaskCard>(
                    assigneeResult.Error);
            }
        }

        // =========================================================
        // 19. Add Labels
        // =========================================================

        var attachedLabelCards = new List<TaskLabelCard>();
        var requestedLabelIds = (request.LabelIds ?? Array.Empty<Guid>())
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (requestedLabelIds.Count > 0)
        {
            IReadOnlyDictionary<Guid, Label>? projectLabelMap = null;
            if (_labelRepository is not null)
            {
                var projectLabels = await _labelRepository.GetByProjectIdAsync(request.ProjectId, cancellationToken);
                projectLabelMap = projectLabels
                    .Where(l => !l.IsDeleted)
                    .ToDictionary(l => l.Id);
            }

            foreach (var labelId in requestedLabelIds)
            {
                if (projectLabelMap is not null)
                {
                    if (!projectLabelMap.TryGetValue(labelId, out var matchedLabel))
                    {
                        continue;
                    }

                    attachedLabelCards.Add(new TaskLabelCard
                    {
                        Id = matchedLabel.Id,
                        Name = matchedLabel.Name,
                        Color = matchedLabel.Color
                    });
                }

                var labelResult = task.AddLabel(labelId);

                if (labelResult.IsFailure)
                {
                    return Result.Failure<TaskCard>(
                        labelResult.Error);
                }
            }
        }

        // =========================================================
        // 18. Add Task
        // =========================================================

        await _taskRepository.AddAsync(
            task,
            cancellationToken);
        await _audit.RecordAsync(
        AuditModule.ProjectManagement, AuditEntityType.Task, task.Id, AuditAction.Create,
        $"Tạo task '{task.Title}'.",
        newValues: new { task.Id, task.ProjectId, task.ColumnId, task.Title, task.Priority, task.StartDate, task.DueDate, Assignees = request.AssigneeIds },
        cancellationToken: cancellationToken);
        await _activity.RecordAsync(
        ActivityType.TaskCreated, task.Id, $"Đã tạo task '{task.Title}'",
        cancellationToken: cancellationToken);
        // =========================================================
        // 19. Save Database
        // =========================================================

        _logger.LogInformation("[CREATE TASK] Before Save");

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        await _publisher.Publish(
            new TaskCreatedEvent(
                task.Id,
                task.ProjectId,
                task.BoardId,
                task.Title,
                reporterId,
                request.AssigneeIds is null
                    ? Array.Empty<Guid>()
                    : request.AssigneeIds),
            cancellationToken);

        if (request.AssigneeIds is not null && request.AssigneeIds.Count > 0)
        {
            await _publisher.Publish(
                new TaskAssignedEvent(task.Id, task.Title, reporterId, request.AssigneeIds, task.ProjectId, task.BoardId),
                cancellationToken);
        }
        // =========================================================
        // 20. Mapping Task -> TaskCard
        // =========================================================

        var result = new TaskCard
        {
            Id = task.Id,
            ProjectId = task.ProjectId,
            BoardId = task.BoardId,
            ColumnId = task.ColumnId,
            Title = task.Title,
            Description = task.Description,
            TaskType = task.TaskType.ToString(),
            Priority = task.Priority.ToString(),
            Status = task.Status.ToString(),
            Position = task.Position,
            Progress = task.Progress,
            StoryPoint = task.StoryPoint,
            EstimateHour = task.EstimateHour,
            StartDate = task.StartDate,
            DueDate = task.DueDate,
            ReporterId = reporterId,
            IsArchived = task.IsArchived,
            CreatedAt = task.CreatedAt,
            Labels = attachedLabelCards,
            Warnings = warnings
        };

        return Result.Success(result);
    }
}