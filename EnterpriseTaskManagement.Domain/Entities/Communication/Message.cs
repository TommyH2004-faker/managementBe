using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Tin nhắn. Cố ý kế thừa BaseEntity (không phải AuditableEntity): nếu có global query filter cho ISoftDelete
/// thì tin đã xóa sẽ biến mất khỏi lịch sử, trong khi chat cần hiển thị "Tin nhắn đã bị thu hồi".
/// Vì vậy Message tự quản lý DeletedAt/DeletedBy và DTO phải ẩn nội dung khi IsDeleted.
/// Không có navigation tới Conversation/Reply/collections để tránh vô tình load dữ liệu lớn;
/// quan hệ chỉ được khai báo bằng FK trong configuration, đọc dữ liệu bằng query/projection.
/// </summary>
public sealed class Message : BaseEntity
{
    public const int ContentMaxLength = 4000;

    private Message()
    {
    }

    private Message(
        Guid conversationId,
        Guid senderId,
        string content,
        MessageType messageType,
        Guid? replyToMessageId,
        Guid? clientMessageId)
    {
        ConversationId = conversationId;
        SenderId = senderId;
        Content = content;
        MessageType = messageType;
        ReplyToMessageId = replyToMessageId;
        ClientMessageId = clientMessageId;
        SentAt = DateTime.UtcNow;
    }

    public Guid ConversationId { get; private set; }

    /// <summary>User.Id của người gửi.</summary>
    public Guid SenderId { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public MessageType MessageType { get; private set; }

    /// <summary>
    /// Id do client sinh ra cho mỗi lần gửi. Retry cùng ClientMessageId sẽ không tạo tin trùng.
    /// </summary>
    public Guid? ClientMessageId { get; private set; }

    /// <summary>Tin được trả lời (phải cùng conversation – handler kiểm tra). Chỉ đặt lúc tạo.</summary>
    public Guid? ReplyToMessageId { get; private set; }

    public DateTime SentAt { get; private set; }

    public DateTime? EditedAt { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    public Guid? DeletedBy { get; private set; }

    // Property chỉ có getter -> EF không map (suy ra từ EditedAt/DeletedAt).
    public bool IsEdited => EditedAt.HasValue;

    public bool IsDeleted => DeletedAt.HasValue;
    public ICollection<MessageAttachment> Attachments { get; private set; } = new List<MessageAttachment>();
    public ICollection<MessageReaction> Reactions { get; private set; } = new List<MessageReaction>();
    public ICollection<MessageMention> Mentions { get; private set; } = new List<MessageMention>();
    public static Result<Message> Create(
        Guid conversationId,
        Guid senderId,
        string? content,
        MessageType messageType,
        Guid? replyToMessageId = null,
        Guid? clientMessageId = null)
    {
        if (conversationId == Guid.Empty ||
            senderId == Guid.Empty ||
            replyToMessageId == Guid.Empty ||
            clientMessageId == Guid.Empty)
        {
            return Result.Failure<Message>(ChatErrors.InvalidMessage);
        }

        var text = content?.Trim() ?? string.Empty;

        // Text và System bắt buộc có nội dung; Image/File/Video/Audio có thể chỉ có đính kèm (content = chú thích).
        var requiresContent =
            messageType == MessageType.Text ||
            messageType == MessageType.System;

        if (requiresContent && text.Length == 0)
            return Result.Failure<Message>(ChatErrors.InvalidMessage);

        if (text.Length > ContentMaxLength)
            return Result.Failure<Message>(ChatErrors.MessageTooLong);

        return Result.Success(
            new Message(
                conversationId,
                senderId,
                text,
                messageType,
                replyToMessageId,
                clientMessageId));
    }

    /// <summary>
    /// Tin hệ thống, ví dụ "A đã thêm B vào nhóm".
    /// </summary>
    public static Result<Message> CreateSystem(
        Guid conversationId,
        Guid actorUserId,
        string content)
        => Create(conversationId, actorUserId, content, MessageType.System);

    /// <summary>
    /// Sửa tin: chỉ người gửi, chỉ tin Text, chưa bị xóa.
    /// </summary>
    public Result Edit(Guid editorUserId, string? content)
    {
        if (IsDeleted)
            return Result.Failure(ChatErrors.MessageDeleted);

        if (MessageType != MessageType.Text)
            return Result.Failure(ChatErrors.MessageNotEditable);

        if (editorUserId != SenderId)
            return Result.Failure(ChatErrors.MessageNotOwned);

        var text = content?.Trim() ?? string.Empty;

        if (text.Length == 0)
            return Result.Failure(ChatErrors.InvalidMessage);

        if (text.Length > ContentMaxLength)
            return Result.Failure(ChatErrors.MessageTooLong);

        if (text == Content)
            return Result.Success();

        Content = text;
        EditedAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Xóa mềm. Người gửi tự xóa được; người khác chỉ xóa được khi canDeleteOthers = true
    /// (handler tính: ConversationMember.IsManager = Owner/Administrator). Nội dung được giữ để audit, DTO phải ẩn khi IsDeleted.
    /// </summary>
    public Result Delete(Guid deletedBy, bool canDeleteOthers)
    {
        if (deletedBy == Guid.Empty)
            return Result.Failure(ChatErrors.InvalidUser);

        if (IsDeleted)
            return Result.Success();

        if (deletedBy != SenderId && !canDeleteOthers)
            return Result.Failure(ChatErrors.MessageNotOwned);

        DeletedAt = DateTime.UtcNow;
        DeletedBy = deletedBy;

        return Result.Success();
    }
}