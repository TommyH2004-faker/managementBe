using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Người được nhắc trong tin nhắn.
/// </summary>
public sealed class MessageMention : BaseEntity
{
    private MessageMention()
    {
    }

    private MessageMention(
        Guid messageId,
        Guid employeeId)
    {
        MessageId = messageId;

        MentionedEmployeeId = employeeId;

        MentionedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Tin nhắn.
    /// </summary>
    public Guid MessageId { get; private set; }
    public Message Message { get; private set; } = default!;
    /// <summary>
    /// Người được mention.
    /// </summary>
    public Guid MentionedEmployeeId { get; private set; }

    /// <summary>
    /// Thời điểm mention.
    /// </summary>
    public DateTime MentionedAt { get; private set; }

    public static Result<MessageMention> Create(
        Guid messageId,
        Guid employeeId)
    {
        if (messageId == Guid.Empty)
            return Result.Failure<MessageMention>(
                CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<MessageMention>(
                CommonErrors.Validation);

        return Result.Success(
            new MessageMention(
                messageId,
                employeeId));
    }
}