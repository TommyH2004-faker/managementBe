using EnterpriseTaskManagement.Domain.Common;

using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Tệp đính kèm của tin nhắn.
/// </summary>
public sealed class MessageAttachment : BaseEntity
{
    private MessageAttachment()
    {
    }

    private MessageAttachment(
        Guid messageId,
        string fileName,
        string originalFileName,
        string fileUrl,
        string contentType,
        long fileSize,
        Guid uploadedBy)
    {
        MessageId = messageId;

        FileName = fileName.Trim();

        OriginalFileName = originalFileName.Trim();

        FileUrl = fileUrl.Trim();

        ContentType = contentType.Trim();

        FileSize = fileSize;

        UploadedBy = uploadedBy;

        UploadedAt = DateTime.UtcNow;

        IsDeleted = false;
    }

    /// <summary>
    /// Tin nhắn.
    /// </summary>
    public Guid MessageId { get; private set; }
        public Message Message { get; private set; } = default!;
    /// <summary>
    /// Tên file lưu trên server.
    /// </summary>
    public string FileName { get; private set; } = default!;


    /// <summary>
    /// Tên file gốc.
    /// </summary>
    public string? ThumbnailUrl { get; private set; }

    public int? Width { get; private set; }

    public int? Height { get; private set; }

    public TimeSpan? Duration { get; private set; }
    public string OriginalFileName { get; private set; } = default!;

    /// <summary>
    /// Đường dẫn file.
    /// </summary>
    public string FileUrl { get; private set; } = default!;

    /// <summary>
    /// MIME Type.
    /// </summary>
    public string ContentType { get; private set; } = default!;

    /// <summary>
    /// Kích thước (Byte).
    /// </summary>
    public long FileSize { get; private set; }

    /// <summary>
    /// Người upload.
    /// </summary>
    public Guid UploadedBy { get; private set; }

    /// <summary>
    /// Thời điểm upload.
    /// </summary>
    public DateTime UploadedAt { get; private set; }

    /// <summary>
    /// Xóa mềm.
    /// </summary>
    public bool IsDeleted { get; private set; }

    public static Result<MessageAttachment> Create(
        Guid messageId,
        string fileName,
        string originalFileName,
        string fileUrl,
        string contentType,
        long fileSize,
        Guid uploadedBy)
    {
        if (messageId == Guid.Empty)
            return Result.Failure<MessageAttachment>(
                CommonErrors.Validation);

        if (uploadedBy == Guid.Empty)
            return Result.Failure<MessageAttachment>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(fileName))
            return Result.Failure<MessageAttachment>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(originalFileName))
            return Result.Failure<MessageAttachment>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(fileUrl))
            return Result.Failure<MessageAttachment>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(contentType))
            return Result.Failure<MessageAttachment>(
                CommonErrors.Validation);

        if (fileSize <= 0)
            return Result.Failure<MessageAttachment>(
                CommonErrors.Validation);

        return Result.Success(
            new MessageAttachment(
                messageId,
                fileName,
                originalFileName,
                fileUrl,
                contentType,
                fileSize,
                uploadedBy));
    }

    /// <summary>
    /// Đổi tên file hiển thị.
    /// </summary>
    public Result Rename(string originalFileName)
    {
        if (string.IsNullOrWhiteSpace(originalFileName))
            return Result.Failure(
                CommonErrors.Validation);

        OriginalFileName = originalFileName.Trim();

        return Result.Success();
    }

    /// <summary>
    /// Chuyển vị trí lưu file.
    /// </summary>
    public Result ChangeLocation(string fileUrl)
    {
        if (string.IsNullOrWhiteSpace(fileUrl))
            return Result.Failure(
                CommonErrors.Validation);

        FileUrl = fileUrl.Trim();

        return Result.Success();
    }

    /// <summary>
    /// Xóa mềm.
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