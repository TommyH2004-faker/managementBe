
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.DeleteTask;

public sealed class DeleteTaskCommandHandler
    : IRequestHandler<DeleteTaskCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITaskNotificationRecipientResolver _recipientResolver;
    private readonly IPublisher _publisher;

    public DeleteTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IActivityTrail activity,
        ICurrentUser currentUser,
        ITaskNotificationRecipientResolver recipientResolver,
        IPublisher publisher)
    {
        _taskItemRepository = taskItemRepository;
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
        // 1. Validate TaskId.
        if (request.TaskId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        // 2. Lấy task cần xóa.
        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
        {
            return Result.Failure(CommonErrors.NotFound);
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

        // 4. Xác định người thực hiện.
        var currentUserId = _currentUser.UserId;

        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Unauthorized);
        }

        var recipientUserIds = await _recipientResolver.ResolveAsync(
            task.Id,
            currentUserId.Value,
            cancellationToken);

        // 5. Thực hiện nghiệp vụ xóa.
        var deleteResult = task.Delete(currentUserId.Value);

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
                currentUserId.Value,
                recipientUserIds),
            cancellationToken);

        return Result.Success();
    }
}
