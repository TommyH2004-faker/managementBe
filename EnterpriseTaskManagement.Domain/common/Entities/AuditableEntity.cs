using EnterpriseTaskManagement.Domain.Common.Interfaces;

namespace EnterpriseTaskManagement.Domain.Common.Entities;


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

    
    public byte[] RowVersion { get; protected set; } = [];

    public virtual void MarkCreated(Guid? userId)
    {
        CreatedAt = DateTime.UtcNow;
        CreatedBy = userId;
    }

    public virtual void MarkUpdated(Guid? userId)
    {
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = userId;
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