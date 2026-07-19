using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Bản nháp tin nhắn của người dùng trong cuộc hội thoại.
/// </summary>
public sealed class MessageDraft : BaseEntity
{
    private MessageDraft()
    {
    }

    private MessageDraft(
        Guid conversationId,
        Guid employeeId,
        string content)
    {
        ConversationId = conversationId;

        EmployeeId = employeeId;

        Content = content.Trim();

        LastModifiedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Cuộc hội thoại.
    /// </summary>
    public Guid ConversationId { get; private set; }

    /// <summary>
    /// Người soạn.
    /// </summary>
    public Guid EmployeeId { get; private set; }
    public Conversation Conversation { get; private set; } = default!;
    /// <summary>
    /// Nội dung bản nháp.
    /// </summary>
    public string Content { get; private set; } = string.Empty;
    public Guid MessageId { get; private set; }

    public Message Message { get; private set; } = default!;
    /// <summary>
    /// Thời điểm cập nhật gần nhất.
    /// </summary>
    public DateTime LastModifiedAt { get; private set; }

    public static Result<MessageDraft> Create(
        Guid conversationId,
        Guid employeeId,
        string content)
    {
        if (conversationId == Guid.Empty)
            return Result.Failure<MessageDraft>(
                CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<MessageDraft>(
                CommonErrors.Validation);

        return Result.Success(
            new MessageDraft(
                conversationId,
                employeeId,
                content ?? string.Empty));
    }

    /// <summary>
    /// Cập nhật nội dung bản nháp.
    /// </summary>
    public Result UpdateContent(string content)
    {
        Content = content?.Trim() ?? string.Empty;

        LastModifiedAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Xóa nội dung bản nháp.
    /// </summary>
    public Result Clear()
    {
        Content = string.Empty;

        LastModifiedAt = DateTime.UtcNow;

        return Result.Success();
    }
}