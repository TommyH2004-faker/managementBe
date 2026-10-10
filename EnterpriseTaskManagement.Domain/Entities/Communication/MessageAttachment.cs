using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Tệp đính kèm của tin nhắn.
/// Luồng: upload trước (MessageId = null) -> gửi tin kèm attachmentIds -> AttachToMessage.
/// </summary>
public sealed class MessageAttachment : BaseEntity
{
    public const int MaxFileNameLength = 255;
    public const int MaxPathLength = 500;
    public const int MaxContentTypeLength = 150;

    private MessageAttachment()
    {
    }

    private MessageAttachment(
        Guid conversationId,
        string fileName,
        string originalFileName,
        string storagePath,
        string contentType,
        long fileSize,
        Guid uploadedBy)
    {
        ConversationId = conversationId;
        FileName = fileName.Trim();
        OriginalFileName = originalFileName.Trim();
        StoragePath = storagePath.Trim();
        ContentType = contentType.Trim().ToLowerInvariant();
        FileSize = fileSize;
        UploadedBy = uploadedBy;
        UploadedAt = DateTime.UtcNow;
        IsDeleted = false;
    }

    /// <summary>Hội thoại chứa file (dùng để kiểm tra quyền tải nhanh).</summary>
    public Guid ConversationId { get; private set; }

    /// <summary>Tin nhắn. Null = đã upload nhưng chưa gắn vào tin nào.</summary>
    public Guid? MessageId { get; private set; }

    public Message? Message { get; private set; }

    /// <summary>Tên file lưu trên server (ngẫu nhiên, không dùng tên người dùng).</summary>
    public string FileName { get; private set; } = default!;

    /// <summary>Tên file gốc để hiển thị.</summary>
    public string OriginalFileName { get; private set; } = default!;

    /// <summary>Khóa/đường dẫn lưu trữ nội bộ. Không phải URL public.</summary>
    public string StoragePath { get; private set; } = default!;

    /// <summary>MIME type đã được server xác thực.</summary>
    public string ContentType { get; private set; } = default!;

    /// <summary>Kích thước (byte).</summary>
    public long FileSize { get; private set; }

    public string? ThumbnailPath { get; private set; }

    public int? Width { get; private set; }

    public int? Height { get; private set; }

    /// <summary>Thời lượng (giây) cho audio/video.</summary>
    public long? DurationSeconds { get; private set; }

    public Guid UploadedBy { get; private set; }

    public DateTime UploadedAt { get; private set; }

    /// <summary>Xóa mềm. Nếu BaseEntity đã có IsDeleted thì xóa dòng này.</summary>
    public bool IsDeleted { get; private set; }

    public bool IsImage => ContentType.StartsWith("image/", StringComparison.Ordinal);

    public static Result<MessageAttachment> Create(
        Guid conversationId,
        string fileName,
        string originalFileName,
        string storagePath,
        string contentType,
        long fileSize,
        Guid uploadedBy)
    {
        if (conversationId == Guid.Empty || uploadedBy == Guid.Empty)
            return Result.Failure<MessageAttachment>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(fileName) ||
            string.IsNullOrWhiteSpace(originalFileName) ||
            string.IsNullOrWhiteSpace(storagePath) ||
            string.IsNullOrWhiteSpace(contentType))
            return Result.Failure<MessageAttachment>(CommonErrors.Validation);

        if (fileName.Length > MaxFileNameLength ||
            originalFileName.Length > MaxFileNameLength ||
            storagePath.Length > MaxPathLength ||
            contentType.Length > MaxContentTypeLength)
            return Result.Failure<MessageAttachment>(CommonErrors.Validation);

        if (fileSize <= 0)
            return Result.Failure<MessageAttachment>(CommonErrors.Validation);

        return Result.Success(new MessageAttachment(
            conversationId, fileName, originalFileName, storagePath,
            contentType, fileSize, uploadedBy));
    }

    /// <summary>Gắn file vào tin nhắn (chỉ người upload, chỉ một lần, đúng hội thoại).</summary>
    public Result AttachToMessage(Guid messageId, Guid conversationId, Guid senderId)
    {
        if (messageId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        if (IsDeleted)
            return Result.Failure(ChatErrors.AttachmentNotFound);

        if (MessageId.HasValue)
            return Result.Failure(ChatErrors.AttachmentAlreadyUsed);

        if (ConversationId != conversationId || UploadedBy != senderId)
            return Result.Failure(ChatErrors.AttachmentNotFound);

        MessageId = messageId;
        return Result.Success();
    }

    public Result SetMediaInfo(
        string? thumbnailPath,
        int? width,
        int? height,
        long? durationSeconds)
    {
        if (width is <= 0 || height is <= 0 || durationSeconds is < 0)
            return Result.Failure(CommonErrors.Validation);

        ThumbnailPath = string.IsNullOrWhiteSpace(thumbnailPath) ? null : thumbnailPath.Trim();
        Width = width;
        Height = height;
        DurationSeconds = durationSeconds;
        return Result.Success();
    }

    public Result Rename(string originalFileName)
    {
        if (string.IsNullOrWhiteSpace(originalFileName) ||
            originalFileName.Length > MaxFileNameLength)
            return Result.Failure(CommonErrors.Validation);

        OriginalFileName = originalFileName.Trim();
        return Result.Success();
    }

    public Result Delete()
    {
        IsDeleted = true;
        return Result.Success();
    }

    public Result Restore()
    {
        IsDeleted = false;
        return Result.Success();
    }
}