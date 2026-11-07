using EnterpriseTaskManagement.Application.Features.Chat.Commands.UploadAttachment;
using EnterpriseTaskManagement.Application.Features.ConversationChat.Queries.GetMessageQuery;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record MessageListItem(
    Guid Id,
    Guid SenderId,
    string? Content,
    int MessageType,
    Guid? ClientMessageId,
    Guid? ReplyToMessageId,
    DateTime SentAt,
    DateTime? EditedAt,
    bool IsDeleted,
    ReplyPreviewItem? ReplyTo,
    IReadOnlyList<MessageReactionItem> Reactions)
{
    public Guid ConversationId { get; init; }
    public string? SenderName { get; init; }
    public IReadOnlyList<AttachmentItem> Attachments { get; init; } = Array.Empty<AttachmentItem>();
    public IReadOnlyList<MentionItem> Mentions { get; init; } = Array.Empty<MentionItem>();
}

public sealed record MentionItem(Guid UserId, string? FullName);