using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Người được tag (@mention) trong tin nhắn.
/// Unique index: MessageId + MentionedUserId.
/// Handler phải kiểm tra người được tag là active member của hội thoại.
/// </summary>
public sealed class MessageMention : BaseEntity
{
    public const int MaxMentionsPerMessage = 20;

    private MessageMention()
    {
    }

    private MessageMention(Guid messageId, Guid mentionedUserId)
    {
        MessageId = messageId;
        MentionedUserId = mentionedUserId;
        MentionedAt = DateTime.UtcNow;
    }

    /// <summary>Tin nhắn.</summary>
    public Guid MessageId { get; private set; }

    public Message Message { get; private set; } = default!;

    /// <summary>Người được tag (User.Id).</summary>
    public Guid MentionedUserId { get; private set; }

    public DateTime MentionedAt { get; private set; }

    public static Result<MessageMention> Create(Guid messageId, Guid mentionedUserId)
    {
        if (messageId == Guid.Empty || mentionedUserId == Guid.Empty)
            return Result.Failure<MessageMention>(CommonErrors.Validation);

        return Result.Success(new MessageMention(messageId, mentionedUserId));
    }
}