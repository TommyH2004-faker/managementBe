using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
public sealed class UpdateTaskCommandHandler
    : IRequestHandler<UpdateTaskCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public UpdateTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _taskItemRepository = taskItemRepository;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _activity = activity;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result> Handle(
        UpdateTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TaskId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
            return Result.Failure(CommonErrors.NotFound);

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(
            task.ProjectId,
            currentUserId,
            cancellationToken);
        if (memberCheck.IsFailure)
            return memberCheck;

        // =========================================================
        // Phân quyền theo trường: Chỉ Admin / PM / Reporter mới được sửa thông tin công việc
        // (Assignee chỉ làm việc qua Move, Checklist, Worklog, Comment, Attachment)
        // =========================================================
        var project = await _projectRepository.GetByIdAsync(
            task.ProjectId,
            cancellationToken);

        bool isManager = project != null && project.ManagerId == currentUserId;
        bool isReporter = task.ReporterId == currentUserId;
        bool isAdmin = _currentUser.IsAdmin;
        bool canEditTaskFields = isAdmin || isManager || isReporter;

        var requestedTitle = request.Title?.Trim() ?? string.Empty;
        var requestedDesc = request.Description?.Trim() ?? string.Empty;

        if (!canEditTaskFields)
        {
            var forbiddenFields = new List<string>();
            if (!string.Equals(requestedTitle, task.Title, StringComparison.Ordinal))
                forbiddenFields.Add("tiêu đề");
            if (!string.Equals(requestedDesc, task.Description ?? string.Empty, StringComparison.Ordinal))
                forbiddenFields.Add("mô tả");
            if (request.Priority != task.Priority)
                forbiddenFields.Add("độ ưu tiên");
            if (request.StartDate != task.StartDate)
                forbiddenFields.Add("ngày bắt đầu");
            if (request.DueDate != task.DueDate)
                forbiddenFields.Add("hạn chót");

            if (forbiddenFields.Count > 0)
            {
                return Result.Failure(new Error(
                    "Task.FieldUpdateForbidden",
                    $"Bạn không có quyền chỉnh sửa các trường: {string.Join(", ", forbiddenFields)}. Chỉ Quản lý dự án, Người giao việc hoặc Quản trị viên mới được chỉnh sửa thông tin công việc.",
                    ErrorType.Forbidden));
            }
        }

        // =========================================================
        // Ràng buộc thời gian với Dự án & Khóa DueDate khi quá hạn
        // =========================================================
        if (project != null)
        {
            if (request.StartDate.HasValue &&
                request.DueDate.HasValue &&
                request.DueDate.Value.Date < request.StartDate.Value.Date)
            {
                return Result.Failure(
                    new Error("Task.InvalidDateRange", "Hạn chót công việc không thể nhỏ hơn ngày bắt đầu.", ErrorType.Validation));
            }

            if (request.StartDate.HasValue && request.StartDate.Value.Date < project.StartDate.Date)
            {
                return Result.Failure(
                    new Error("Task.StartDateBeforeProject", $"Ngày bắt đầu công việc ({request.StartDate.Value:dd/MM/yyyy}) không thể sớm hơn ngày bắt đầu của dự án ({project.StartDate:dd/MM/yyyy}).", ErrorType.Validation));
            }

            if (request.DueDate.HasValue && project.EndDate.HasValue && request.DueDate.Value.Date > project.EndDate.Value.Date)
            {
                return Result.Failure(
                    new Error("Task.DueDateAfterProject", $"Hạn chót công việc ({request.DueDate.Value:dd/MM/yyyy}) không được vượt quá ngày kết thúc của dự án ({project.EndDate.Value:dd/MM/yyyy}). Công việc không thể kéo dài hơn dự án.", ErrorType.Validation));
            }

            // Nếu task đã quá hạn mà có thay đổi DueDate, chỉ cho phép Quản lý dự án hoặc Admin thực hiện
            if (task.IsOverdue && request.DueDate != task.DueDate)
            {
                var isManagerOrAdmin = isAdmin || isManager;
                if (!isManagerOrAdmin)
                {
                    return Result.Failure(
                        new Error("Task.DueDateLocked", "Công việc đã quá hạn. Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền gia hạn thời hạn chót.", ErrorType.Forbidden));
                }
            }
        }

        var oldValues = new { task.Title, task.Description, task.Priority, task.StartDate, task.DueDate };
        var updateResult = task.Update(
            request.Title,
            request.Description);

        if (updateResult.IsFailure)
            return updateResult;

        var priorityResult = task.ChangePriority(
            request.Priority);

        if (priorityResult.IsFailure)
            return priorityResult;

        var scheduleResult = task.SetSchedule(
            request.StartDate,
            request.DueDate);

        if (scheduleResult.IsFailure)
            return scheduleResult;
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
            var changedFields = new List<string>();
            if (!string.Equals(oldValues.Title, task.Title, StringComparison.Ordinal))
                changedFields.Add("tiêu đề");
            if (!string.Equals(oldValues.Description, task.Description, StringComparison.Ordinal))
                changedFields.Add("mô tả");
            if (oldValues.Priority != task.Priority)
                changedFields.Add("độ ưu tiên");
            if (oldValues.StartDate != task.StartDate)
                changedFields.Add("ngày bắt đầu");
            if (oldValues.DueDate != task.DueDate)
                changedFields.Add("hạn chót");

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
                        string.Join(", ", changedFields)),
                    cancellationToken);
            }
        }

        return Result.Success();
    }
}