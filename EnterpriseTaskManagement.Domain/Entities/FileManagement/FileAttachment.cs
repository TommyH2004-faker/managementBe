using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.FileManagementEnum;

namespace EnterpriseTaskManagement.Domain.Entities.FileManagement;

/// <summary>
/// Liên kết file với một thực thể trong hệ thống.
/// </summary>
public sealed class FileAttachment : BaseEntity
{
    private FileAttachment()
    {
    }

    private FileAttachment(
        Guid fileId,
        AttachmentEntityType entityType,
        Guid entityId,
        Guid attachedBy)
    {
        FileId = fileId;

        EntityType = entityType;

        EntityId = entityId;

        AttachedBy = attachedBy;

        AttachedAt = DateTime.UtcNow;

        IsActive = true;
    }

    /// <summary>
    /// File.
    /// </summary>
    public Guid FileId { get; private set; }

    /// <summary>
    /// Loại thực thể.
    /// </summary>
    public AttachmentEntityType EntityType { get; private set; }

    /// <summary>
    /// Id của thực thể.
    /// </summary>
    public Guid EntityId { get; private set; }

    /// <summary>
    /// Người đính kèm.
    /// </summary>
    public Guid AttachedBy { get; private set; }

    /// <summary>
    /// Thời điểm đính kèm.
    /// </summary>
    public DateTime AttachedAt { get; private set; }

    /// <summary>
    /// Còn hiệu lực.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<FileAttachment> Create(
        Guid fileId,
        AttachmentEntityType entityType,
        Guid entityId,
        Guid attachedBy)
    {
        if (fileId == Guid.Empty)
            return Result.Failure<FileAttachment>(CommonErrors.Validation);

        if (entityId == Guid.Empty)
            return Result.Failure<FileAttachment>(CommonErrors.Validation);

        if (attachedBy == Guid.Empty)
            return Result.Failure<FileAttachment>(CommonErrors.Validation);

        return Result.Success(
            new FileAttachment(
                fileId,
                entityType,
                entityId,
                attachedBy));
    }

    /// <summary>
    /// Gỡ file khỏi thực thể.
    /// </summary>
    public Result Remove()
    {
        IsActive = false;

        return Result.Success();
    }

    /// <summary>
    /// Gắn lại file.
    /// </summary>
    public Result Restore()
    {
        IsActive = true;

        return Result.Success();
    }
}