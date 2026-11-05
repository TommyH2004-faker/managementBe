using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks;

public sealed class TaskAssignmentNotificationHandler :
    INotificationHandler<TaskUnassignedEvent>,
    INotificationHandler<TaskCompletedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly IProjectNotificationRecipientResolver _projectRecipientResolver;
    private readonly ILogger<TaskAssignmentNotificationHandler> _logger;

    public TaskAssignmentNotificationHandler(
        INotificationService notificationService,
        IProjectNotificationRecipientResolver projectRecipientResolver,
        ILogger<TaskAssignmentNotificationHandler> logger)
    {
        _notificationService = notificationService;
        _projectRecipientResolver = projectRecipientResolver;
        _logger = logger;
    }

    public async Task Handle(
        TaskUnassignedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var recipients = await _projectRecipientResolver.ResolveActiveMembersAsync(
                notification.ProjectId,
                notification.ActorUserId,
                cancellationToken);

            await _notificationService.SendToUsersAsync(
                "Phân công task thay đổi",
                $"Một thành viên đã được gỡ khỏi task '{notification.TaskTitle}'.",
                NotificationType.Assignment,
                NotificationPriority.Normal,
                notification.ActorUserId,
                recipients,
                notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: "TASK_UNASSIGNED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify task unassignment for {TaskId}", notification.TaskId);
        }
    }

    public async Task Handle(
        TaskCompletedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var recipients = await _projectRecipientResolver.ResolveActiveMembersAsync(
                notification.ProjectId,
                notification.ActorUserId,
                cancellationToken);

            await _notificationService.SendToUsersAsync(
                "Task đã hoàn thành",
                $"Task '{notification.TaskTitle}' đã được đánh dấu hoàn thành.",
                NotificationType.Task,
                NotificationPriority.Normal,
                notification.ActorUserId,
                recipients,
                notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: "TASK_COMPLETED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify task completion for {TaskId}", notification.TaskId);
        }
    }
}
