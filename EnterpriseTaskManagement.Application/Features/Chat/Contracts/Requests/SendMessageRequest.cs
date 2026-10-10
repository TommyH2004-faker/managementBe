namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record SendMessageRequest(
    string? Content,
    Guid? ClientMessageId,
    Guid? ReplyToMessageId,
    List<Guid>? MentionedUserIds,
    List<Guid>? AttachmentIds);