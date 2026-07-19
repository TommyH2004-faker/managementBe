
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

/// <summary>
/// Tệp đính kèm của dự án.
/// </summary>
public sealed class ProjectAttachment : BaseEntity
{
    private ProjectAttachment()
    {
    }

    private ProjectAttachment(
        Guid projectId,
        string fileName,
        string originalFileName,
        string fileUrl,
        string contentType,
        long fileSize,
        Guid uploadedBy)
    {
        ProjectId = projectId;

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
    /// Id dự án.
    /// </summary>
    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = default!;

    /// <summary>
    /// Tên file lưu trên server.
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
    /// Kiểu MIME.
    /// </summary>
    public string ContentType { get; private set; } = default!;

    /// <summary>
    /// Kích thước (byte).
    /// </summary>
    public long FileSize { get; private set; }

    /// <summary>
    /// Người tải lên (EmployeeProfileId).
    /// </summary>
    public Guid UploadedBy { get; private set; }

    /// <summary>
    /// Thời điểm tải lên.
    /// </summary>
    public DateTime UploadedAt { get; private set; }

    /// <summary>
    /// Đã xóa mềm hay chưa.
    /// </summary>
    public bool IsDeleted { get; private set; }

    public static Result<ProjectAttachment> Create(
        Guid projectId,
        string fileName,
        string originalFileName,
        string fileUrl,
        string contentType,
        long fileSize,
        Guid uploadedBy)
    {
        if (projectId == Guid.Empty)
            return Result.Failure<ProjectAttachment>(CommonErrors.Validation);

        if (uploadedBy == Guid.Empty)
            return Result.Failure<ProjectAttachment>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(fileName))
            return Result.Failure<ProjectAttachment>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(fileUrl))
            return Result.Failure<ProjectAttachment>(CommonErrors.Validation);

        if (fileSize <= 0)
            return Result.Failure<ProjectAttachment>(CommonErrors.Validation);

        return Result.Success(
            new ProjectAttachment(
                projectId,
                fileName,
                originalFileName,
                fileUrl,
                contentType,
                fileSize,
                uploadedBy));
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