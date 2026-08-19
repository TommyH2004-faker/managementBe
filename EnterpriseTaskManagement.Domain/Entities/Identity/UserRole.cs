

using EnterpriseTaskManagement.Domain.Common;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents a role assignment for a user.
/// </summary>
public sealed class UserRole : AuditableEntity
{
    private UserRole()
    {
    }

    private UserRole(
        Guid userId,
        Guid roleId,
        bool isPrimary,
        Guid? assignedBy)
    {
        UserId = userId;
        RoleId = roleId;

        IsPrimary = isPrimary;

        AssignedBy = assignedBy;

        AssignedAt = DateTime.UtcNow;

        
    }

    public Guid UserId { get; private set; }

    public Guid RoleId { get; private set; }
    public Role Role  { get; private set; } = default!;
    /// <summary>
    /// Primary role of user.
    /// </summary>
    public bool IsPrimary { get; private set; }

    /// <summary>
    /// User who assigned this role.
    /// </summary>
    public Guid? AssignedBy { get; private set; }

    public DateTime AssignedAt { get; private set; }



    public static UserRole Create(
        Guid userId,
        Guid roleId,
        bool isPrimary,
        Guid? assignedBy)
    {
        return new UserRole(
            userId,
            roleId,
            isPrimary,
            assignedBy);
    }

}