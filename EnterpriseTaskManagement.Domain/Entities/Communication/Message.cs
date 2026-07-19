using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;


namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Tin nhắn trong cuộc hội thoại.
/// </summary>
public sealed class Message : BaseEntity
{
    private readonly List<MessageAttachment> _attachments = new();

    private readonly List<MessageRead> _reads = new();

    private Message()
    {
    }

    private Message(
        Guid conversationId,
        Guid senderId,
        string content,
        MessageType messageType)
    {
        ConversationId = conversationId;

        SenderId = senderId;

        Content = content.Trim();

        MessageType = messageType;

        SentAt = DateTime.UtcNow;

        IsEdited = false;

        IsDeleted = false;
    }

    /// <summary>
    /// Cuộc hội thoại.
    /// </summary>
    public Guid ConversationId { get; private set; }

    /// <summary>
    /// Người gửi.
    /// </summary>
    public Guid SenderId { get; private set; }

    /// <summary>
    /// Nội dung.
    /// </summary>
    public string Content { get; private set; } = default!;

    /// <summary>
    /// Loại tin nhắn.
    /// </summary>
    public MessageType MessageType { get; private set; }

    /// <summary>
    /// Tin nhắn trả lời.
    /// </summary>
    public Guid? ReplyToMessageId { get; private set; }
    public Conversation Conversation { get; private set; } = default!;
    public Conversation Conversations { get; private set; } = default!;
    public IReadOnlyCollection<MessageAttachment> Attachments
    => _attachments.AsReadOnly();

    public IReadOnlyCollection<MessageRead> Reads
        => _reads.AsReadOnly();

        public Message? ReplyToMessage { get; private set; }

        public Message? ForwardFromMessage { get; private set; }
    /// <summary>
    /// Thời điểm gửi.
    /// </summary>
    public DateTime SentAt { get; private set; }
    public Guid? ForwardFromMessageId { get; private set; }

    public Guid? ForwardFromConversationId { get; private set; }

    public int ReactionCount { get; private set; }

    public bool IsPinned { get; private set; }

    /// <summary>
    /// Thời điểm sửa.
    /// </summary>
    public DateTime? EditedAt { get; private set; }

    /// <summary>
    /// Đã chỉnh sửa.
    /// </summary>
    public bool IsEdited { get; private set; }

    /// <summary>
    /// Xóa mềm.
    /// </summary>
    public bool IsDeleted { get; private set; }


    private readonly List<MessageReaction> _reactions = new();

    private readonly List<MessageMention> _mentions = new();
    public IReadOnlyCollection<MessageReaction> Reactions
    => _reactions.AsReadOnly();

    public IReadOnlyCollection<MessageMention> Mentions
        => _mentions.AsReadOnly();
    private readonly List<MessageDraft> _drafts = new();

    public IReadOnlyCollection<MessageDraft> Drafts
        => _drafts.AsReadOnly();
    public static Result<Message> Create(
        Guid conversationId,
        Guid senderId,
        string content,
        MessageType messageType)
    {
        if (conversationId == Guid.Empty)
            return Result.Failure<Message>(
                CommonErrors.Validation);

        if (senderId == Guid.Empty)
            return Result.Failure<Message>(
                CommonErrors.Validation);

        if (messageType == MessageType.Text &&
            string.IsNullOrWhiteSpace(content))
        {
            return Result.Failure<Message>(
                CommonErrors.Validation);
        }

        return Result.Success(
            new Message(
                conversationId,
                senderId,
                content ?? string.Empty,
                messageType));
    }

    /// <summary>
    /// Chỉnh sửa nội dung.
    /// </summary>
    public Result Edit(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure(
                CommonErrors.Validation);

        Content = content.Trim();

        EditedAt = DateTime.UtcNow;

        IsEdited = true;

        return Result.Success();
    }

    /// <summary>
    /// Trả lời tin nhắn.
    /// </summary>
    public Result Reply(Guid messageId)
    {
        if (messageId == Guid.Empty)
            return Result.Failure(
                CommonErrors.Validation);

        ReplyToMessageId = messageId;

        return Result.Success();
    }

    /// <summary>
    /// Thu hồi/Xóa mềm.
    /// </summary>
    public Result Delete()
    {
        IsDeleted = true;

        return Result.Success();
    }

    /// <summary>
    /// Khôi phục.
    /// </summary>
    public Result Restore()
    {
        IsDeleted = false;

        return Result.Success();
    }
}