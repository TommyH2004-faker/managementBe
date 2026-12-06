using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskMoveEvent;

public sealed class TaskMovedEventHandler : INotificationHandler<TaskMovedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ITaskNotificationRecipientResolver _taskRecipients;
    private readonly ILogger<TaskMovedEventHandler> _logger;

    public TaskMovedEventHandler(
        INotificationService notificationService,
        ITaskItemRepository taskItemRepository,
        ITaskNotificationRecipientResolver taskRecipients,
        ILogger<TaskMovedEventHandler> logger)
    {
        _notificationService = notificationService;
        _taskItemRepository = taskItemRepository;
        _taskRecipients = taskRecipients;
        _logger = logger;
    }

    public async Task Handle(TaskMovedEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            // Chặn toàn bộ các chuyển trạng thái thuộc Workflow chuẩn để không bao giờ phát TASK_MOVED spam/trùng:
            // - Todo <-> InProgress: chỉ ghi ActivityLog, không gửi Notification
            // - * -> Review: dùng TASK_SUBMITTED_FOR_REVIEW
            // - Review -> Done: dùng TASK_APPROVED
            // - Done -> InProgress: dùng TASK_REOPENED
            var isTodoInProgressToggle =
                (notification.OldStatus == Domain.Enums.TaskManagementEnum.TaskStatus.Todo &&
                 notification.NewStatus == Domain.Enums.TaskManagementEnum.TaskStatus.InProgress) ||
                (notification.OldStatus == Domain.Enums.TaskManagementEnum.TaskStatus.InProgress &&
                 notification.NewStatus == Domain.Enums.TaskManagementEnum.TaskStatus.Todo);

            if (isTodoInProgressToggle ||
                notification.NewStatus == Domain.Enums.TaskManagementEnum.TaskStatus.Done ||
                notification.NewStatus == Domain.Enums.TaskManagementEnum.TaskStatus.Review ||
                notification.OldStatus == Domain.Enums.TaskManagementEnum.TaskStatus.Done)
            {
                return;
            }

            var task = await _taskItemRepository.GetByIdAsync(notification.TaskId, cancellationToken);
            if (task is null)
                return;

            var recipientUserIds = await _taskRecipients.ResolveAsync(
                notification.TaskId,
                notification.MovedByUserId,
                cancellationToken);

            if (recipientUserIds.Count == 0)
                return;

            var statusText = notification.NewStatus.HasValue
                ? $" ({notification.NewStatus.Value})"
                : string.Empty;

            await _notificationService.SendToUsersAsync(
                title: "Trạng thái công việc đã thay đổi",
                content: $"Task '{notification.TaskTitle}' đã được chuyển sang cột '{notification.ColumnName}'{statusText}.",
                type: NotificationType.Task,
                priority: NotificationPriority.Normal,
                senderUserId: notification.MovedByUserId,
                recipientUserIds: recipientUserIds,
                taskId: notification.TaskId,
                projectId: notification.ProjectId ?? task.ProjectId,
                boardId: notification.BoardId ?? task.BoardId,
                notificationCode: "TASK_MOVED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send move task notification for task {TaskId}", notification.TaskId);
        }
    }
}
