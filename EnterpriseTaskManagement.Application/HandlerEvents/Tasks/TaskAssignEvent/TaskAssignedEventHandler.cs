using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskAssignEvent;

public sealed class TaskAssignedEventHandler : INotificationHandler<TaskAssignedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly IProjectNotificationRecipientResolver _projectRecipients;
    private readonly ILogger<TaskAssignedEventHandler> _logger;

    public TaskAssignedEventHandler(
        INotificationService notificationService,
        IProjectNotificationRecipientResolver projectRecipients,
        ILogger<TaskAssignedEventHandler> logger)
    {
        _notificationService = notificationService;
        _projectRecipients = projectRecipients;
        _logger = logger;
    }

    public async Task Handle(TaskAssignedEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            if (!notification.ProjectId.HasValue)
                return;

            var recipients = await _projectRecipients.ResolveActiveMembersAsync(
                notification.ProjectId.Value,
                notification.AssignedByUserId,
                cancellationToken);

            await _notificationService.SendToUsersAsync(
                title: "Phân công task thay đổi",
                content: $"Task '{notification.TaskTitle}' đã được phân công cho thành viên trong dự án.",
                type: NotificationType.Assignment,
                priority: NotificationPriority.High,
                senderUserId: notification.AssignedByUserId,
                recipientUserIds: recipients,
                taskId: notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: "TASK_ASSIGNED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send assignment notification for task {TaskId}", notification.TaskId);
        }
    }
}
