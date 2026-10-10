namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record NotificationDto(
    Guid Id,
    string Type,
    string Title,
    string Content,
    Guid? ConversationId,
    Guid? MessageId,
    string? SenderName,
    DateTime CreatedAt,
    bool IsRead);

public sealed record NotificationPage(
    IReadOnlyList<NotificationDto> Items,
    int Total);

public sealed record UnreadCountDto(
    int General,
    int Mention);