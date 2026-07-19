
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Cảm xúc của người dùng đối với tin nhắn.
/// </summary>
public sealed class MessageReaction : BaseEntity
{
    private MessageReaction()
    {
    }

    private MessageReaction(
        Guid messageId,
        Guid employeeId,
        MessageReactionType reactionType)
    {
        MessageId = messageId;

        EmployeeId = employeeId;

        ReactionType = reactionType;

        ReactedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Tin nhắn.
    /// </summary>

    public Guid MessageId { get; private set; }

    public Message Message { get; private set; } = default!;
    /// <summary>
    /// Người thả cảm xúc.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Loại cảm xúc.
    /// </summary>
    public MessageReactionType ReactionType { get; private set; }

    /// <summary>
    /// Thời điểm thả cảm xúc.
    /// </summary>
    public DateTime ReactedAt { get; private set; }

    public static Result<MessageReaction> Create(
        Guid messageId,
        Guid employeeId,
        MessageReactionType reactionType)
    {
        if (messageId == Guid.Empty)
            return Result.Failure<MessageReaction>(
                CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<MessageReaction>(
                CommonErrors.Validation);

        return Result.Success(
            new MessageReaction(
                messageId,
                employeeId,
                reactionType));
    }

    /// <summary>
    /// Đổi cảm xúc.
    /// </summary>
    public Result ChangeReaction(
        MessageReactionType reactionType)
    {
        ReactionType = reactionType;

        ReactedAt = DateTime.UtcNow;

        return Result.Success();
    }
}