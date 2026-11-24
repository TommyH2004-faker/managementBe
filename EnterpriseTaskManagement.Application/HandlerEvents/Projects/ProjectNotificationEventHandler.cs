using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Projects;

public sealed class ProjectNotificationEventHandler :
    INotificationHandler<ProjectMemberAddedEvent>,
    INotificationHandler<ProjectMemberRemovedEvent>,
    INotificationHandler<ProjectStatusChangedEvent>,
    INotificationHandler<ProjectUpdatedEvent>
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
            "Bạn đã được thêm vào dự án",
            $"Bạn đã được thêm vào dự án '{notification.ProjectName}'.",
            "PROJECT_MEMBER_ADDED",
            NotificationDeduplication.BuildUserActionKey("PROJECT_MEMBER_ADDED", notification.ProjectId, $"{notification.AddedUserId}:{notification.ActorUserId}"),
            cancellationToken);

    public Task Handle(
        ProjectMemberRemovedEvent notification,
        CancellationToken cancellationToken)
        => SendToUserAsync(
            notification.ProjectId,
            notification.RemovedUserId,
            notification.ActorUserId,
            "Bạn đã bị gỡ khỏi dự án",
            $"Bạn đã bị gỡ khỏi dự án '{notification.ProjectName}'.",
            "PROJECT_MEMBER_REMOVED",
            NotificationDeduplication.BuildUserActionKey("PROJECT_MEMBER_REMOVED", notification.ProjectId, $"{notification.RemovedUserId}:{notification.ActorUserId}"),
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
                deduplicationKey: NotificationDeduplication.BuildUserActionKey(
                    "PROJECT_STATUS_CHANGED",
                    notification.ProjectId,
                    $"{notification.FromStatus}->{notification.ToStatus}"),
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify project status change for {ProjectId}", notification.ProjectId);
        }
    }

    public async Task Handle(
        ProjectUpdatedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            if (notification.FieldChanges is null || notification.FieldChanges.Count == 0)
                return;

            var recipients = await _recipientResolver.ResolveActiveMembersAsync(
                notification.ProjectId,
                notification.ActorUserId,
                cancellationToken);

            if (recipients.Count == 0)
                return;

            var summary = string.Join("; ", notification.FieldChanges.Select(c => $"{c.Field}: {c.OldValue} → {c.NewValue}"));
            var isImportantChange = notification.FieldChanges.Any(c =>
                c.Field.Contains("kết thúc", StringComparison.OrdinalIgnoreCase) ||
                c.Field.Contains("Quản lý", StringComparison.OrdinalIgnoreCase));

            await _notificationService.SendToUsersAsync(
                "Dự án đã được cập nhật",
                $"Dự án '{notification.ProjectName}' có cập nhật: {summary}.",
                NotificationType.Project,
                isImportantChange ? NotificationPriority.High : NotificationPriority.Normal,
                notification.ActorUserId,
                recipients,
                projectId: notification.ProjectId,
                notificationCode: "PROJECT_UPDATED",
                deduplicationKey: NotificationDeduplication.BuildUserActionKey(
                    "PROJECT_UPDATED",
                    notification.ProjectId,
                    summary),
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify project update for {ProjectId}", notification.ProjectId);
        }
    }

    private async Task SendToUserAsync(
        Guid projectId,
        Guid recipientUserId,
        Guid actorUserId,
        string title,
        string content,
        string code,
        string deduplicationKey,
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
                deduplicationKey: deduplicationKey,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify project event {Code} for {ProjectId}", code, projectId);
        }
    }
}
