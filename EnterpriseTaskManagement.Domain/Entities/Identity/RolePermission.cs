using EnterpriseTaskManagement.Domain.Common.Entities;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents the assignment of a permission to a role.
/// </summary>
public sealed class RolePermission : AuditableEntity
{
    private RolePermission()
    {
    }

    private RolePermission(
        Guid roleId,
        Guid permissionId,
        Guid? assignedBy)
    {
        RoleId = roleId;
        PermissionId = permissionId;

        AssignedBy = assignedBy;
        AssignedAt = DateTime.UtcNow;
    }

    public Guid RoleId { get; private set; }

    public Guid PermissionId { get; private set; }

    /// <summary>
    /// User who granted this permission.
    /// </summary>
    public Guid? AssignedBy { get; private set; }

    public DateTime AssignedAt { get; private set; }

    public Role Role { get; private set; } = default!;

    public Permission Permission { get; private set; } = default!;

    public static RolePermission Create(
        Guid roleId,
        Guid permissionId,
        Guid? assignedBy)
    {
        return new RolePermission(
            roleId,
            permissionId,
            assignedBy);
    }
}