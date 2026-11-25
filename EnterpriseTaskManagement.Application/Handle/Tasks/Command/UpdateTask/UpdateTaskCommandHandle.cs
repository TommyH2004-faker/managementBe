using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using Microsoft.Extensions.Options;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
public sealed class UpdateTaskCommandHandler
    : IRequestHandler<UpdateTaskCommand, Result<UpdateTaskResult>>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ITaskScheduleValidator _scheduleValidator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;
    private readonly NotificationOptions _notificationOptions;

    public UpdateTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        ITaskScheduleValidator scheduleValidator,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher,
        IOptions<NotificationOptions>? notificationOptions = null)
    {
        _taskItemRepository = taskItemRepository;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _scheduleValidator = scheduleValidator;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _activity = activity;
        _currentUser = currentUser;
        _publisher = publisher;
        _notificationOptions = notificationOptions?.Value ?? new NotificationOptions();
    }

    public async Task<Result<UpdateTaskResult>> Handle(
        UpdateTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TaskId == Guid.Empty)
            return Result.Failure<UpdateTaskResult>(CommonErrors.Validation);

        if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
            return Result.Failure<UpdateTaskResult>(CommonErrors.Unauthorized);

        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
            return Result.Failure<UpdateTaskResult>(CommonErrors.NotFound);

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(
            task.ProjectId,
            currentUserId,
            cancellationToken);
        if (memberCheck.IsFailure)
            return Result.Failure<UpdateTaskResult>(memberCheck.Error);

        // =========================================================
        // Phân quyền theo trường (TaskFieldAuthorization):
        // Nhóm "Nội dung & lịch" chỉ Admin / PM / Reporter được sửa
        // =========================================================
        var project = await _projectRepository.GetByIdAsync(
            task.ProjectId,
            cancellationToken);

        if (project is null || project.IsDeleted)
            return Result.Failure<UpdateTaskResult>(ProjectErrors.ProjectNotFound);

        bool isManager = project.ManagerId == currentUserId;
        bool isReporter = task.ReporterId == currentUserId;
        bool isAdmin = _currentUser.IsAdmin;
        bool canEditTaskFields = TaskFieldAuthorization.CanManageContentAndSchedule(isAdmin, isManager, isReporter);

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.ModifyTask, isAdmin || isManager);
        if (guardResult.IsFailure)
            return Result.Failure<UpdateTaskResult>(guardResult.Error);

        var requestedTitle = request.Title?.Trim() ?? string.Empty;
        var requestedDesc = request.Description?.Trim() ?? string.Empty;

        if (!canEditTaskFields)
        {
            var forbiddenFields = TaskFieldAuthorization.GetForbiddenContentFields(
                task.Title,
                task.Description,
                task.Priority,
                task.StartDate,
                task.DueDate,
                requestedTitle,
                requestedDesc,
                request.Priority,
                request.StartDate,
                request.DueDate);

            if (forbiddenFields.Count > 0)
            {
                return Result.Failure<UpdateTaskResult>(new Error(
                    "Task.FieldUpdateForbidden",
                    $"Bạn không có quyền chỉnh sửa các trường: {string.Join(", ", forbiddenFields)}. Chỉ Quản lý dự án, Người giao việc hoặc Quản trị viên mới được chỉnh sửa thông tin công việc.",
                    ErrorType.Forbidden));
            }
        }

        // =========================================================
        // Ràng buộc thời gian tập trung (Dự án, Subtask không vòng lặp, cảnh báo lệch ngày Dependency)
        // Reporter/PM/Admin đều được gia hạn task quá hạn (không còn Task.DueDateLocked)
        // =========================================================
        var scheduleValidation = await _scheduleValidator.ValidateTaskScheduleAsync(
            project,
            request.StartDate,
            request.DueDate,
            rejectPastDueDate: false,
            currentTaskId: task.Id,
            parentTaskId: task.ParentTaskId,
            cancellationToken: cancellationToken);
        if (scheduleValidation.IsFailure)
            return Result.Failure<UpdateTaskResult>(scheduleValidation.Error);

        var warnings = scheduleValidation.Value ?? Array.Empty<string>();

        var oldValues = new { task.Title, task.Description, task.Priority, task.StartDate, task.DueDate };
        var updateResult = task.Update(
            request.Title,
            request.Description);

        if (updateResult.IsFailure)
            return Result.Failure<UpdateTaskResult>(updateResult.Error);

        var priorityResult = task.ChangePriority(
            request.Priority);

        if (priorityResult.IsFailure)
            return Result.Failure<UpdateTaskResult>(priorityResult.Error);

        var scheduleResult = task.SetSchedule(
            request.StartDate,
            request.DueDate);

        if (scheduleResult.IsFailure)
            return Result.Failure<UpdateTaskResult>(scheduleResult.Error);
        await _audit.RecordAsync(
        AuditModule.ProjectManagement, AuditEntityType.Task, task.Id, AuditAction.Update,
        $"Cập nhật task '{task.Title}'.",
        oldValues,
        new { request.Title, request.Description, request.Priority, request.StartDate, request.DueDate },
        cancellationToken: cancellationToken);
        await _activity.RecordAsync(
        ActivityType.TaskUpdated, task.Id, "Đã cập nhật task",
        oldValues.DueDate != request.DueDate
            ? $"Hạn chót: {oldValues.DueDate:dd/MM/yyyy} → {request.DueDate:dd/MM/yyyy}"
            : null,
        cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        if (_currentUser.UserId is Guid actorUserId && actorUserId != Guid.Empty)
        {
            var tz = _notificationOptions.DisplayTimeZone;
            var changedFields = new List<string>();
            var fieldChanges = new List<FieldChange>();

            if (!string.Equals(oldValues.Title, task.Title, StringComparison.Ordinal))
            {
                changedFields.Add("tiêu đề");
                fieldChanges.Add(new FieldChange("Tiêu đề", oldValues.Title, task.Title));
            }
            if (!string.Equals(oldValues.Description, task.Description, StringComparison.Ordinal))
            {
                changedFields.Add("mô tả");
                fieldChanges.Add(new FieldChange("Mô tả", "cũ", "đã cập nhật"));
            }
            if (oldValues.Priority != task.Priority)
            {
                changedFields.Add("độ ưu tiên");
                fieldChanges.Add(new FieldChange("Độ ưu tiên", oldValues.Priority.ToString(), task.Priority.ToString()));
            }
            if (oldValues.StartDate != task.StartDate)
            {
                changedFields.Add("ngày bắt đầu");
                fieldChanges.Add(new FieldChange("Ngày bắt đầu", NotificationTimeFormatter.FormatDate(oldValues.StartDate, tz), NotificationTimeFormatter.FormatDate(task.StartDate, tz)));
            }
            if (oldValues.DueDate != task.DueDate)
            {
                changedFields.Add("hạn chót");
                fieldChanges.Add(new FieldChange("Hạn chót", NotificationTimeFormatter.FormatDate(oldValues.DueDate, tz), NotificationTimeFormatter.FormatDate(task.DueDate, tz)));
            }

            if (changedFields.Count > 0)
            {
                await _publisher.Publish(
                    new TaskUpdatedEvent(
                        task.Id,
                        task.ProjectId,
                        task.BoardId,
                        task.Title,
                        actorUserId,
                        changedFields,
                        string.Join(", ", changedFields),
                        fieldChanges),
                    cancellationToken);
            }
        }

        return Result.Success(new UpdateTaskResult(task.Id, warnings));
    }
}