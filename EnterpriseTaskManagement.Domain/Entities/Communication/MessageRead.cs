
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Trạng thái đã đọc của tin nhắn.
/// </summary>
public sealed class MessageRead : BaseEntity
{
    private MessageRead()
    {
    }

    private MessageRead(
        Guid messageId,
        Guid employeeId)
    {
        MessageId = messageId;

        EmployeeId = employeeId;

        DeliveredAt = DateTime.UtcNow;

        IsRead = false;
    }

    /// <summary>
    /// Tin nhắn.
    /// </summary>
    public Guid MessageId { get; private set; }


    public Message Message { get; private set; } = default!;
    /// <summary>
    /// Tin nhắn.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Đã nhận tin.
    /// </summary>
    public DateTime DeliveredAt { get; private set; }

    /// <summary>
    /// Thời điểm đọc.
    /// </summary>
    public DateTime? ReadAt { get; private set; }

    /// <summary>
    /// Đã đọc.
    /// </summary>
    public bool IsRead { get; private set; }

    public static Result<MessageRead> Create(
        Guid messageId,
        Guid employeeId)
    {
        if (messageId == Guid.Empty)
            return Result.Failure<MessageRead>(
                CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<MessageRead>(
                CommonErrors.Validation);

        return Result.Success(
            new MessageRead(
                messageId,
                employeeId));
    }

    /// <summary>
    /// Đánh dấu đã đọc.
    /// </summary>
    public Result MarkAsRead()
    {
        if (IsRead)
            return Result.Success();

        IsRead = true;

        ReadAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Đánh dấu chưa đọc.
    /// </summary>
    public Result MarkAsUnread()
    {
        IsRead = false;

        ReadAt = null;

        return Result.Success();
    }
}