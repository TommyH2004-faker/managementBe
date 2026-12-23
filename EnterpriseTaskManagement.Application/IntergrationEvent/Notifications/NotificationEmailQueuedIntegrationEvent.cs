using EnterpriseTaskManagement.Domain.Common.Interfaces;

namespace EnterpriseTaskManagement.Application.IntergrationEvent.Notifications;

public sealed record NotificationEmailQueuedIntegrationEvent(
    Guid NotificationId,
    Guid RecipientUserId,
    string RecipientEmail,
    string RecipientFullName,
    string Title,
    string Content,
    string DeepLinkPath,
    string? NotificationCode,
    string? SenderName,
    DateTime CreatedAtUtc) : IIntegrationEvent;
