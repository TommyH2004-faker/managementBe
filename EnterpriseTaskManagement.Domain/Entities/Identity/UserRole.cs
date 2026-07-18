using EnterpriseTaskManagement.Domain.Common.Entities;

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
        Guid? assignedBy,
        DateTime? expiredAt)
    {
        UserId = userId;
        RoleId = roleId;

        IsPrimary = isPrimary;

        AssignedBy = assignedBy;

        AssignedAt = DateTime.UtcNow;

        ExpiredAt = expiredAt;
    }

    public Guid UserId { get; private set; }

    public Guid RoleId { get; private set; }

    /// <summary>
    /// Primary role of user.
    /// </summary>
    public bool IsPrimary { get; private set; }

    /// <summary>
    /// User who assigned this role.
    /// </summary>
    public Guid? AssignedBy { get; private set; }

    public DateTime AssignedAt { get; private set; }

    public DateTime? ExpiredAt { get; private set; }

    public User User { get; private set; } = default!;

    public Role Role { get; private set; } = default!;

    public static UserRole Create(
        Guid userId,
        Guid roleId,
        bool isPrimary,
        Guid? assignedBy,
        DateTime? expiredAt = null)
    {
        return new UserRole(
            userId,
            roleId,
            isPrimary,
            assignedBy,
            expiredAt);
    }

    public bool IsExpired()
        => ExpiredAt.HasValue &&
           ExpiredAt.Value <= DateTime.UtcNow;
}