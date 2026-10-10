namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record NotificationItem(
    Guid Id,
    string Type,
    string Title,
    string Content,
    Guid? ConversationId,
    Guid? MessageId,
    Guid? SenderId,
    string? SenderName,
    DateTime CreatedAt);