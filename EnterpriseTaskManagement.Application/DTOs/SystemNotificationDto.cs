
namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record SystemNotificationPage(
    IReadOnlyList<SystemNotificationDto> Items,
    int Total);

public sealed record SystemNotificationDto(
    Guid Id,
    string Type,
    string Title,
    string Content,
    string Priority,
    string Status,
    Guid? CreatedBy,
    string? SenderName,
    DateTime CreatedAt,
    Guid? TaskId,
    Guid? ConversationId,
    Guid? MessageId,
    IReadOnlyList<SystemNotificationRecipientDto> Recipients);

public sealed record SystemNotificationRecipientDto(
    Guid UserId,
    bool IsRead,
    DateTime? ReadAt,
    DateTime DeliveredAt,
    bool IsArchived,
    bool IsDeleted);
