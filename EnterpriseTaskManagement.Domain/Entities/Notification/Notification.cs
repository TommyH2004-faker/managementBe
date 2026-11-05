using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Notification;

/// <summary>
/// Thông báo.
/// </summary>
public sealed class Notification : AggregateRoot
{
    private readonly List<NotificationRecipient> _recipients = new();

    private Notification()
    {
    }

    private Notification(
        string title,
        string content,
        NotificationType type,
        NotificationPriority priority,
        Guid createdBy)
    {
        Title = title.Trim();

        Content = content.Trim();

        Type = type;

        Priority = priority;

        Status = NotificationStatus.Draft;

        CreatedBy = createdBy;

        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Tiêu đề.
    /// </summary>
    public string Title { get; private set; } = default!;

    /// <summary>
    /// Nội dung.
    /// </summary>
    public string Content { get; private set; } = default!;

    /// <summary>
    /// Loại thông báo.
    /// </summary>
    public NotificationType Type { get; private set; }

    /// <summary>
    /// Độ ưu tiên.
    /// </summary>
    public NotificationPriority Priority { get; private set; }

    /// <summary>
    /// Trạng thái.
    /// </summary>
    public NotificationStatus Status { get; private set; }

    /// <summary>
    /// Dùng để liên kết các thông báo cùng một transaction.
    /// </summary>
    public Guid? CorrelationId { get; private set; }

    /// <summary>
    /// Cuộc trò chuyện liên quan (thông báo @mention trong chat).
    /// </summary>
    public Guid? ConversationId { get; private set; }

    /// <summary>
    /// Tin nhắn liên quan (thông báo @mention trong chat).
    /// </summary>
    public Guid? MessageId { get; private set; }

    /// <summary>
    /// Task liên quan (thông báo task, assignment, comment, mention trong task).
    /// </summary>
    public Guid? TaskId { get; private set; }

    public Guid? ProjectId { get; private set; }

    public Guid? BoardId { get; private set; }

    public string? NotificationCode { get; private set; }

    public string? DeduplicationKey { get; private set; }

    /// <summary>
    /// Thời điểm phát hành.
    /// </summary>
    public DateTime? PublishedAt { get; private set; }

    public IReadOnlyCollection<NotificationRecipient> Recipients
        => _recipients.AsReadOnly();

    public static Result<Notification> Create(
        string title,
        string content,
        NotificationType type,
        NotificationPriority priority,
        Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure<Notification>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure<Notification>(
                CommonErrors.Validation);

        if (createdBy == Guid.Empty)
            return Result.Failure<Notification>(
                CommonErrors.Validation);

        return Result.Success(
            new Notification(
                title,
                content,
                type,
                priority,
                createdBy));
    }

    /// <summary>
    /// Cập nhật nội dung.
    /// </summary>
    public Result Update(
        string title,
        string content,
        NotificationPriority priority)
    {
        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure(CommonErrors.Validation);

        Title = title.Trim();

        Content = content.Trim();

        Priority = priority;

        return Result.Success();
    }

    /// <summary>
    /// Gắn liên kết tới cuộc trò chuyện và tin nhắn.
    /// </summary>
    public Result SetChatReference(Guid conversationId, Guid messageId)
    {
        if (conversationId == Guid.Empty || messageId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        ConversationId = conversationId;

        MessageId = messageId;

        return Result.Success();
    }

    /// <summary>
    /// Gắn liên kết tới Task.
    /// </summary>
    public Result SetTaskReference(Guid taskId)
    {
        if (taskId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        TaskId = taskId;

        return Result.Success();
    }

    public Result SetProjectReference(Guid projectId, Guid? boardId = null)
    {
        if (projectId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        ProjectId = projectId;
        BoardId = boardId;
        return Result.Success();
    }

    public Result SetNotificationCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure(CommonErrors.Validation);

        NotificationCode = code.Trim();
        return Result.Success();
    }

    public Result SetDeduplicationKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return Result.Failure(CommonErrors.Validation);

        DeduplicationKey = key.Trim();
        return Result.Success();
    }

    /// <summary>
    /// Phát hành.
    /// </summary>
    public Result Publish()
    {
        Status = NotificationStatus.Published;

        PublishedAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Hủy thông báo.
    /// </summary>
    public Result Cancel()
    {
        Status = NotificationStatus.Cancelled;

        return Result.Success();
    }

   public Result AddRecipient(NotificationRecipient recipient)
{
    if (_recipients.Any(x => x.UserId == recipient.UserId))
        return Result.Failure(CommonErrors.Validation);

    _recipients.Add(recipient);

    return Result.Success();
}

public Result RemoveRecipient(Guid userId)
{
    var recipient = _recipients.FirstOrDefault(x => x.UserId == userId);

    if (recipient is null)
        return Result.Failure(CommonErrors.NotFound);

    _recipients.Remove(recipient);

    return Result.Success();
}
}