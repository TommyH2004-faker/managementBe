namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record NotificationItem(
    Guid Id,
    string Type,
    string Title,
    string Content,
    Guid? ConversationId,
    Guid? MessageId,
    Guid? TaskId,
    Guid? SenderId,
    string? SenderName,
    DateTime CreatedAt,
    bool IsRead = false,
    Guid? ProjectId = null,
    Guid? BoardId = null,
    string? NotificationCode = null);