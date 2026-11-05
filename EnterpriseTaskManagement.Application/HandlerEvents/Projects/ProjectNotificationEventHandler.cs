using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Projects;

public sealed class ProjectNotificationEventHandler :
    INotificationHandler<ProjectMemberAddedEvent>,
    INotificationHandler<ProjectMemberRemovedEvent>,
    INotificationHandler<ProjectStatusChangedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly IProjectNotificationRecipientResolver _recipientResolver;
    private readonly ILogger<ProjectNotificationEventHandler> _logger;

    public ProjectNotificationEventHandler(
        INotificationService notificationService,
        IProjectNotificationRecipientResolver recipientResolver,
        ILogger<ProjectNotificationEventHandler> logger)
    {
        _notificationService = notificationService;
        _recipientResolver = recipientResolver;
        _logger = logger;
    }

    public Task Handle(
        ProjectMemberAddedEvent notification,
        CancellationToken cancellationToken)
        => SendToUserAsync(
            notification.ProjectId,
            notification.AddedUserId,
            notification.ActorUserId,
            notification.ProjectName,
            "Bạn đã được thêm vào dự án",
            $"Bạn đã được thêm vào dự án '{notification.ProjectName}'.",
            "PROJECT_MEMBER_ADDED",
            cancellationToken);

    public Task Handle(
        ProjectMemberRemovedEvent notification,
        CancellationToken cancellationToken)
        => SendToUserAsync(
            notification.ProjectId,
            notification.RemovedUserId,
            notification.ActorUserId,
            notification.ProjectName,
            "Bạn đã bị gỡ khỏi dự án",
            $"Bạn đã bị gỡ khỏi dự án '{notification.ProjectName}'.",
            "PROJECT_MEMBER_REMOVED",
            cancellationToken);

    public async Task Handle(
        ProjectStatusChangedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var recipients = await _recipientResolver.ResolveActiveMembersAsync(
                notification.ProjectId,
                notification.ActorUserId,
                cancellationToken);

            await _notificationService.SendToUsersAsync(
                "Trạng thái dự án đã thay đổi",
                $"Dự án '{notification.ProjectName}' đã chuyển từ {notification.FromStatus} sang {notification.ToStatus}.",
                NotificationType.Project,
                NotificationPriority.Normal,
                notification.ActorUserId,
                recipients,
                projectId: notification.ProjectId,
                notificationCode: "PROJECT_STATUS_CHANGED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify project status change for {ProjectId}", notification.ProjectId);
        }
    }

    private async Task SendToUserAsync(
        Guid projectId,
        Guid recipientUserId,
        Guid actorUserId,
        string projectName,
        string title,
        string content,
        string code,
        CancellationToken cancellationToken)
    {
        try
        {
            await _notificationService.SendToUsersAsync(
                title,
                content,
                NotificationType.Project,
                NotificationPriority.Normal,
                actorUserId,
                new[] { recipientUserId },
                projectId: projectId,
                notificationCode: code,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify project event {Code} for {ProjectId}", code, projectId);
        }
    }
}
