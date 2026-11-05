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
    private readonly IProjectNotificationRecipientResolver _projectRecipients;
    private readonly ILogger<TaskMovedEventHandler> _logger;

    public TaskMovedEventHandler(
        INotificationService notificationService,
        ITaskItemRepository taskItemRepository,
        IProjectNotificationRecipientResolver projectRecipients,
        ILogger<TaskMovedEventHandler> logger)
    {
        _notificationService = notificationService;
        _taskItemRepository = taskItemRepository;
        _projectRecipients = projectRecipients;
        _logger = logger;
    }

    public async Task Handle(TaskMovedEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            var task = await _taskItemRepository.GetByIdAsync(notification.TaskId, cancellationToken);
            if (task is null)
                return;

            var recipientUserIds = await _projectRecipients.ResolveActiveMembersAsync(
                notification.ProjectId!.Value,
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
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: "TASK_MOVED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send move task notification for task {TaskId}", notification.TaskId);
        }
    }
}
