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
    private readonly ITaskAssignmentGuard? _assignmentGuard;
    private readonly IColumnConcurrencyGuard? _concurrencyGuard;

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
        ILabelRepository? labelRepository = null,
        ITaskAssignmentGuard? assignmentGuard = null,
        IColumnConcurrencyGuard? concurrencyGuard = null)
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
        _assignmentGuard = assignmentGuard;
        _concurrencyGuard = concurrencyGuard;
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

        if (!_currentUser.IsAdmin &&
            await _projectAccessService.IsViewerOnlyAsync(project.Id, reporterId, cancellationToken))
        {
            return Result.Failure<TaskCard>(new Error(
                "Task.ViewerCannotCreate",
                "Thành viên có quyền Chỉ xem không thể tạo công việc mới.",
                ErrorType.Forbidden));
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
        // 4-19. Thực thi phần đọc cột, kiểm tra WIP và lưu DB trong khóa cột (TH2)
        // =========================================================
        async Task<Result<TaskCard>> ExecuteCreationAsync(CancellationToken ct)
        {
            var localWarnings = new List<string>(warnings);

            var column = await _columnRepository.GetByIdAsync(
                request.ColumnId,
                ct);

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

            if (status == Domain.Enums.TaskManagementEnum.TaskStatus.Done)
            {
                return Result.Failure<TaskCard>(new Error(
                    "Task.CannotCreateDirectlyInDone",
                    "Không thể tạo công việc trực tiếp ở cột Hoàn thành (Done). Công việc phải đi qua bước Kiểm duyệt (Review).",
                    ErrorType.Validation));
            }

            if (status == Domain.Enums.TaskManagementEnum.TaskStatus.Review)
            {
                return Result.Failure<TaskCard>(new Error(
                    "Task.InvalidInitialStatus",
                    "Công việc mới chỉ có thể được tạo ở trạng thái Cần làm (Todo) hoặc Đang thực hiện (InProgress).",
                    ErrorType.Validation));
            }

            if (project.Status == Domain.Enums.ProjectManagementEnum.ProjectStatus.Planning &&
                status != Domain.Enums.TaskManagementEnum.TaskStatus.Todo)
            {
                return Result.Failure<TaskCard>(new Error(
                    "Project.PlanningOnlyTodoAllowed",
                    "Dự án đang ở giai đoạn Lên kế hoạch (Planning). Chỉ được phép tạo công việc chuẩn bị ở cột Cần làm (Todo); Quản lý dự án vui lòng kích hoạt dự án trước khi thực thi.",
                    ErrorType.Validation));
            }

            var wipResult = await _wipLimitChecker.EnsureCanAddAsync(
                column,
                additionalCount: 1,
                excludeTaskId: null,
                cancellationToken: ct);
            if (wipResult.IsFailure)
            {
                return Result.Failure<TaskCard>(wipResult.Error);
            }

            var scheduleValidation = await _scheduleValidator.ValidateTaskScheduleAsync(
                project,
                request.StartDate,
                request.DueDate,
                rejectPastDueDate: true,
                currentTaskId: null,
                parentTaskId: request.ParentTaskId,
                cancellationToken: ct);
            if (scheduleValidation.IsFailure)
            {
                return Result.Failure<TaskCard>(scheduleValidation.Error);
            }
            if (scheduleValidation.Value is { Count: > 0 })
            {
                localWarnings.AddRange(scheduleValidation.Value);
            }

            var position =
                await _taskRepository.GetNextPositionAsync(
                    request.ColumnId,
                    ct);

            DateTime? startDateUtc = request.StartDate.HasValue
                ? DateTime.SpecifyKind(request.StartDate.Value, DateTimeKind.Utc)
                : null;

            DateTime? dueDateUtc = request.DueDate.HasValue
                ? DateTime.SpecifyKind(request.DueDate.Value, DateTimeKind.Utc)
                : null;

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

            _logger.LogInformation(
                "[CREATE TASK] ReporterId = {ReporterId}",
                reporterId);

            var positionResult = task.SetPosition(position);
            if (positionResult.IsFailure)
            {
                return Result.Failure<TaskCard>(positionResult.Error);
            }

            var statusResult = task.ChangeStatus(status);
            if (statusResult.IsFailure)
            {
                return Result.Failure<TaskCard>(statusResult.Error);
            }

            var requestedAssigneeIds = (request.AssigneeIds ?? Array.Empty<Guid>())
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToList();

            if (requestedAssigneeIds.Count > 0)
            {
                if (_assignmentGuard is not null)
                {
                    var guardCheck = await _assignmentGuard.ValidateAddAssigneesAsync(
                        request.ProjectId,
                        reporterId,
                        _currentUser.IsAdmin,
                        requestedAssigneeIds,
                        ct);
                    if (guardCheck.IsFailure)
                    {
                        return Result.Failure<TaskCard>(guardCheck.Error);
                    }
                }
                else
                {
                    foreach (var employeeId in requestedAssigneeIds)
                    {
                        var isMember = await _projectAccessService.IsMemberOrManagerAsync(
                            request.ProjectId,
                            employeeId,
                            ct);
                        if (!isMember)
                        {
                            return Result.Failure<TaskCard>(new Error(
                                "Task.InvalidAssignee",
                                "Người thực hiện được gán phải là thành viên hợp lệ của dự án.",
                                ErrorType.Validation));
                        }
                    }
                }
            }

            foreach (var employeeId in requestedAssigneeIds)
            {
                var assigneeResult = task.AddAssignee(employeeId, reporterId);
                if (assigneeResult.IsFailure)
                {
                    return Result.Failure<TaskCard>(assigneeResult.Error);
                }
            }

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
                    var projectLabels = await _labelRepository.GetByProjectIdAsync(request.ProjectId, ct);
                    projectLabelMap = projectLabels
                        .Where(l => !l.IsDeleted)
                        .ToDictionary(l => l.Id);
                }

                foreach (var labelId in requestedLabelIds)
                {
                    if (projectLabelMap is not null)
                    {
                        if (!projectLabelMap.TryGetValue(labelId, out var matchedLabel))
                            continue;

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
                        return Result.Failure<TaskCard>(labelResult.Error);
                    }
                }
            }

            await _taskRepository.AddAsync(task, ct);
            await _audit.RecordAsync(
                AuditModule.ProjectManagement, AuditEntityType.Task, task.Id, AuditAction.Create,
                $"Tạo task '{task.Title}'.",
                newValues: new { task.Id, task.ProjectId, task.ColumnId, task.Title, task.Priority, task.StartDate, task.DueDate, Assignees = request.AssigneeIds },
                cancellationToken: ct);
            await _activity.RecordAsync(
                ActivityType.TaskCreated, task.Id, $"Đã tạo task '{task.Title}'",
                cancellationToken: ct);

            _logger.LogInformation("[CREATE TASK] Before Save");
            await _unitOfWork.SaveChangesAsync(ct);

            return Result.Success(new TaskCard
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
                Version = _taskRepository.GetCurrentVersion(task),
                Labels = attachedLabelCards,
                Warnings = localWarnings
            });
        }

        var createResult = _concurrencyGuard is not null
            ? await _concurrencyGuard.ExecuteWithColumnLocksAsync(
                new[] { request.ColumnId },
                ExecuteCreationAsync,
                cancellationToken)
            : await ExecuteCreationAsync(cancellationToken);

        if (createResult.IsFailure)
            return createResult;

        var createdCard = createResult.Value!;

        // Phát sự kiện SignalR / Thông báo SAU KHI transaction đã commit
        await _publisher.Publish(
            new TaskCreatedEvent(
                createdCard.Id,
                createdCard.ProjectId,
                createdCard.BoardId,
                createdCard.Title,
                reporterId,
                request.AssigneeIds is null
                    ? Array.Empty<Guid>()
                    : request.AssigneeIds),
            cancellationToken);

        if (request.AssigneeIds is not null && request.AssigneeIds.Count > 0)
        {
            await _publisher.Publish(
                new TaskAssignedEvent(createdCard.Id, createdCard.Title, reporterId, request.AssigneeIds, createdCard.ProjectId, createdCard.BoardId),
                cancellationToken);
        }

        return Result.Success(createdCard);
    }
}