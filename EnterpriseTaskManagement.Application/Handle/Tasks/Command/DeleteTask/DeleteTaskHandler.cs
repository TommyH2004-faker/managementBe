
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.DeleteTask;

public sealed class DeleteTaskCommandHandler
    : IRequestHandler<DeleteTaskCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITaskNotificationRecipientResolver _recipientResolver;
    private readonly IPublisher _publisher;

    public DeleteTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IActivityTrail activity,
        ICurrentUser currentUser,
        ITaskNotificationRecipientResolver recipientResolver,
        IPublisher publisher)
    {
        _taskItemRepository = taskItemRepository;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _activity = activity;
        _currentUser = currentUser;
        _recipientResolver = recipientResolver;
        _publisher = publisher;
    }

    public async Task<Result> Handle(
        DeleteTaskCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate TaskId & User.
        if (request.TaskId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Unauthorized);
        }

        // 2. Lấy task cần xóa.
        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null || task.IsDeleted)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        // 2.1. Kiểm tra dự án & quyền xóa: Chỉ Admin hoặc PM của đúng dự án mới được xóa Task.
        var project = await _projectRepository.GetByIdAsync(task.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
        {
            return Result.Failure(ProjectErrors.ProjectNotFound);
        }

        bool isAdmin = _currentUser.IsAdmin;
        bool isManager = project.ManagerId == currentUserId ||
                         await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId, cancellationToken);

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.ModifyTask, isAdmin || isManager);
        if (guardResult.IsFailure)
        {
            return guardResult;
        }

        if (!isAdmin && !isManager)
        {
            return Result.Failure(new Error(
                "Task.DeleteForbidden",
                "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền xóa công việc.",
                ErrorType.Forbidden));
        }

        // 2.2. Chặn xóa Task đang ở trạng thái Done (phải Reopen về InProgress trước khi xóa).
        if (task.Status == TaskStatusEnum.Done)
        {
            return Result.Failure(new Error(
                "Task.CannotDeleteDoneTask",
                "Không thể xóa công việc đã hoàn thành (Done). Vui lòng mở lại (Reopen) công việc về Đang thực hiện trước khi xóa.",
                ErrorType.Validation));
        }

        // 3. Lưu dữ liệu trước khi xóa để ghi Audit.
        var oldValues = new
        {
            task.Id,
            task.ProjectId,
            task.BoardId,
            task.ColumnId,
            task.Title,
            task.Description,
            task.Status,
            task.Priority,
            task.StartDate,
            task.DueDate,
            task.IsArchived
        };

        var recipientUserIds = await _recipientResolver.ResolveAsync(
            task.Id,
            currentUserId,
            cancellationToken);

        // 5. Thực hiện nghiệp vụ xóa.
        var deleteResult = task.Delete(currentUserId);

        if (deleteResult.IsFailure)
        {
            return deleteResult;
        }

        // 6. Audit: ghi nhận lịch sử xóa task.
        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Task,
            task.Id,
            AuditAction.Delete,
            $"Xóa task '{task.Title}'.",
            oldValues: oldValues,
            cancellationToken: cancellationToken);

        // 7. Activity: ghi nhận hoạt động xóa task.
        await _activity.RecordAsync(
            ActivityType.TaskDeleted,
            task.Id,
            $"Đã xóa task '{task.Title}'.",
            cancellationToken: cancellationToken);

        // 8. Đánh dấu xóa trong repository.
        await _taskItemRepository.DeleteAsync(
            task,
            cancellationToken);

        // 9. Lưu thay đổi.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _publisher.Publish(
            new TaskDeletedEvent(
                task.Id,
                task.ProjectId,
                task.BoardId,
                task.Title,
                currentUserId,
                recipientUserIds),
            cancellationToken);

        return Result.Success();
    }
}
