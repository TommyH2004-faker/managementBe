using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Tệp đính kèm của Task.
/// </summary>
public sealed class TaskAttachment : BaseEntity
{
    private TaskAttachment()
    {
    }

    private TaskAttachment(
        Guid taskId,
        string fileName,
        string originalFileName,
        string fileUrl,
        string contentType,
        long fileSize,
        Guid uploadedBy)
    {
        TaskId = taskId;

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
    /// Task sở hữu file.
    /// </summary>
    public Guid TaskId { get; private set; }

    /// <summary>
    /// Tên file lưu trên hệ thống.
    /// </summary>
    public string FileName { get; private set; } = default!;

    /// <summary>
    /// Tên file gốc.
    /// </summary>
    public string OriginalFileName { get; private set; } = default!;

    /// <summary>
    /// Đường dẫn lưu file.
    /// </summary>
    public string FileUrl { get; private set; } = default!;

    /// <summary>
    /// MIME Type.
    /// </summary>
    public string ContentType { get; private set; } = default!;

    /// <summary>
    /// Kích thước file (byte).
    /// </summary>
    public long FileSize { get; private set; }

    /// <summary>
    /// Người upload (EmployeeProfileId).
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

    public static Result<TaskAttachment> Create(
        Guid taskId,
        string fileName,
        string originalFileName,
        string fileUrl,
        string contentType,
        long fileSize,
        Guid uploadedBy)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<TaskAttachment>(
                CommonErrors.Validation);

        if (uploadedBy == Guid.Empty)
            return Result.Failure<TaskAttachment>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(fileName))
            return Result.Failure<TaskAttachment>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(originalFileName))
            return Result.Failure<TaskAttachment>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(fileUrl))
            return Result.Failure<TaskAttachment>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(contentType))
            return Result.Failure<TaskAttachment>(
                CommonErrors.Validation);

        if (fileSize <= 0)
            return Result.Failure<TaskAttachment>(
                CommonErrors.Validation);

        return Result.Success(
            new TaskAttachment(
                taskId,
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
    /// Di chuyển file sang vị trí khác.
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
    /// Xóa mềm file.
    /// </summary>
    public Result Delete()
    {
        IsDeleted = true;

        return Result.Success();
    }

    /// <summary>
    /// Khôi phục file.
    /// </summary>
    public Result Restore()
    {
        IsDeleted = false;

        return Result.Success();
    }
}