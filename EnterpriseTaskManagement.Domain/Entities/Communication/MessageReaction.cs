using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Cảm xúc của người dùng đối với tin nhắn.
/// Quy tắc: mỗi người chỉ có 1 reaction trên mỗi tin
/// (unique index: MessageId + UserId).
/// </summary>
public sealed class MessageReaction : BaseEntity
{
    private MessageReaction()
    {
    }

    private MessageReaction(
        Guid messageId,
        Guid userId,
        MessageReactionType reactionType)
    {
        MessageId = messageId;
        UserId = userId;
        ReactionType = reactionType;
        ReactedAt = DateTime.UtcNow;
    }

    /// <summary>Tin nhắn.</summary>
    public Guid MessageId { get; private set; }

    public Message Message { get; private set; } = default!;

    /// <summary>Người thả cảm xúc (User.Id, theo quy ước chung của module chat).</summary>
    public Guid UserId { get; private set; }

    public MessageReactionType ReactionType { get; private set; }

    public DateTime ReactedAt { get; private set; }

    public static Result<MessageReaction> Create(
        Guid messageId,
        Guid userId,
        MessageReactionType reactionType)
    {
        if (messageId == Guid.Empty || userId == Guid.Empty)
            return Result.Failure<MessageReaction>(CommonErrors.Validation);

        if (!Enum.IsDefined(reactionType))
            return Result.Failure<MessageReaction>(CommonErrors.Validation);

        return Result.Success(new MessageReaction(messageId, userId, reactionType));
    }

    /// <summary>
    /// Đổi cảm xúc. Cùng loại thì không làm gì (idempotent).
    /// </summary>
    public Result ChangeReaction(MessageReactionType reactionType)
    {
        if (!Enum.IsDefined(reactionType))
            return Result.Failure(CommonErrors.Validation);

        if (ReactionType == reactionType)
            return Result.Success();

        ReactionType = reactionType;
        ReactedAt = DateTime.UtcNow;
        return Result.Success();
    }
}