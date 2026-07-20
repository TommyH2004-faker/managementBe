using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.FileManagementEnum;

namespace EnterpriseTaskManagement.Domain.Entities.FileManagement;

/// <summary>
/// Đại diện cho một file được lưu trữ trong hệ thống.
/// Chỉ lưu metadata, không lưu nội dung file.
/// </summary>
public sealed class StoredFile : AggregateRoot
{
    private StoredFile()
    {
    }

    private StoredFile(
        string originalFileName,
        string fileName,
        string extension,
        string mimeType,
        long size,
        StorageProvider storageProvider,
        string storagePath,
        string? checksum,
        Guid uploadedBy)
    {
        OriginalFileName = originalFileName.Trim();

        FileName = fileName.Trim();

        Extension = extension.Trim().ToLowerInvariant();

        MimeType = mimeType.Trim();

        Size = size;

        StorageProvider = storageProvider;

        StoragePath = storagePath.Trim();

        Checksum = checksum?.Trim();

        UploadedBy = uploadedBy;

        UploadedAt = DateTime.UtcNow;

        Status = FileStatus.Active;
    }

    /// <summary>
    /// Tên file gốc.
    /// </summary>
    public string OriginalFileName { get; private set; } = default!;

    /// <summary>
    /// Tên file được lưu.
    /// </summary>
    public string FileName { get; private set; } = default!;

    /// <summary>
    /// Phần mở rộng.
    /// </summary>
    public string Extension { get; private set; } = default!;

    /// <summary>
    /// Mime Type.
    /// </summary>
    public string MimeType { get; private set; } = default!;

    /// <summary>
    /// Kích thước (Byte).
    /// </summary>
    public long Size { get; private set; }

    /// <summary>
    /// Nhà cung cấp lưu trữ.
    /// </summary>
    public StorageProvider StorageProvider { get; private set; }

    /// <summary>
    /// Đường dẫn lưu trữ.
    /// </summary>
    public string StoragePath { get; private set; } = default!;

    /// <summary>
    /// Hash kiểm tra tính toàn vẹn.
    /// </summary>
    public string? Checksum { get; private set; }

    /// <summary>
    /// Người upload.
    /// </summary>
    public Guid UploadedBy { get; private set; }

    /// <summary>
    /// Thời điểm upload.
    /// </summary>
    public DateTime UploadedAt { get; private set; }

    /// <summary>
    /// Trạng thái file.
    /// </summary>
    public FileStatus Status { get; private set; }

    public static Result<StoredFile> Create(
        string originalFileName,
        string fileName,
        string extension,
        string mimeType,
        long size,
        StorageProvider storageProvider,
        string storagePath,
        string? checksum,
        Guid uploadedBy)
    {
        if (string.IsNullOrWhiteSpace(originalFileName))
            return Result.Failure<StoredFile>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(fileName))
            return Result.Failure<StoredFile>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(extension))
            return Result.Failure<StoredFile>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(mimeType))
            return Result.Failure<StoredFile>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(storagePath))
            return Result.Failure<StoredFile>(CommonErrors.Validation);

        if (uploadedBy == Guid.Empty)
            return Result.Failure<StoredFile>(CommonErrors.Validation);

        if (size <= 0)
            return Result.Failure<StoredFile>(CommonErrors.Validation);

        return Result.Success(
            new StoredFile(
                originalFileName,
                fileName,
                extension,
                mimeType,
                size,
                storageProvider,
                storagePath,
                checksum,
                uploadedBy));
    }

    /// <summary>
    /// Di chuyển file.
    /// </summary>
    public Result Move(string newPath)
    {
        if (string.IsNullOrWhiteSpace(newPath))
            return Result.Failure(CommonErrors.Validation);

        StoragePath = newPath.Trim();

        return Result.Success();
    }

    /// <summary>
    /// Đánh dấu file đã xóa.
    /// </summary>
    public Result Delete(Guid? userId)
    {
        Status = FileStatus.Deleted;

        SoftDelete(userId);

        return Result.Success();
    }

    /// <summary>
    /// Khôi phục file.
    /// </summary>
    public Result RestoreFile()
    {
        Status = FileStatus.Active;

        Restore();

        return Result.Success();
    }

    /// <summary>
    /// Đánh dấu file lưu trữ.
    /// </summary>
    public Result Archive()
    {
        Status = FileStatus.Archived;

        return Result.Success();
    }

    /// <summary>
    /// Kích hoạt lại file.
    /// </summary>
    public Result Activate()
    {
        Status = FileStatus.Active;

        return Result.Success();
    }
}