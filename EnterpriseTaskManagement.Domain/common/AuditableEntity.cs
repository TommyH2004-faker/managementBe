using EnterpriseTaskManagement.Domain.Common.Interfaces;

namespace EnterpriseTaskManagement.Domain.Common;

public abstract class AuditableEntity
    : BaseEntity,
      IAuditable,
      ISoftDelete
{
    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; protected set; }

    public DateTime? UpdatedAt { get; protected set; }

    public Guid? UpdatedBy { get; protected set; }

    public bool IsDeleted { get; protected set; }

    public DateTime? DeletedAt { get; protected set; }

    public Guid? DeletedBy { get; protected set; }

    


    public virtual void MarkCreated(Guid? userId)
    {
        if (CreatedAt == default)
        {
            CreatedAt = DateTime.UtcNow;
        }

        // Chỉ gán nếu userId có giá trị, hoặc nếu CreatedBy chưa từng được gán trước đó
        if (userId.HasValue && userId.Value != Guid.Empty)
        {
            CreatedBy = userId.Value;
        }
    }

    public virtual void MarkUpdated(Guid? userId)
    {
        UpdatedAt = DateTime.UtcNow;
        if (userId.HasValue && userId.Value != Guid.Empty)
        {
            UpdatedBy = userId.Value;
        }
    }

    public virtual void SoftDelete(Guid? userId)
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        DeletedBy = userId;
    }

    public virtual void Restore()
    {
        IsDeleted = false;
        DeletedAt = null;
        DeletedBy = null;
    }
}