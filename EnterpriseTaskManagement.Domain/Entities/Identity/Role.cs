using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity.Enums;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents a security role.
/// Aggregate Root.
/// </summary>
public sealed class Role : AggregateRoot
{
    private readonly List<RolePermission> _rolePermissions = new();
    private readonly List<UserRole> _userRoles = new();

    private Role()
    {
    }

    private Role(
        RoleCode code,
        string displayName,
        string description,
        RoleType roleType,
        int priority,
        bool isSystem)
    {
        Code = code;
        DisplayName = displayName.Trim();
        Description = description.Trim();

        RoleType = roleType;
        Priority = priority;

        IsSystem = isSystem;
        IsActive = true;
    }

    public RoleCode Code { get; private set; } = default!;

    public string DisplayName { get; private set; } = default!;

    public string Description { get; private set; } = string.Empty;

    public RoleType RoleType { get; private set; }

    /// <summary>
    /// Higher value = higher authority.
    /// </summary>
    public int Priority { get; private set; }

    public bool IsSystem { get; private set; }

    public bool IsActive { get; private set; }

    public IReadOnlyCollection<RolePermission> RolePermissions
        => _rolePermissions.AsReadOnly();

    public IReadOnlyCollection<UserRole> UserRoles
        => _userRoles.AsReadOnly();

    public static Result<Role> Create(
        RoleCode code,
        string displayName,
        string description,
        RoleType roleType,
        int priority,
        bool isSystem = false)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return Result.Failure<Role>(
                RoleErrors.DisplayNameRequired);

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure<Role>(
                RoleErrors.DescriptionRequired);

        if (priority < 0)
            return Result.Failure<Role>(
                RoleErrors.InvalidPriority);

        var role = new Role(
            code,
            displayName,
            description,
            roleType,
            priority,
            isSystem);

        return Result.Success(role);
    }

    public Result Rename(string displayName)
    {
        if (IsSystem)
            return Result.Failure(
                RoleErrors.CannotRenameSystemRole);

        if (string.IsNullOrWhiteSpace(displayName))
            return Result.Failure(
                RoleErrors.DisplayNameRequired);

        DisplayName = displayName.Trim();

        return Result.Success();
    }

    public Result ChangeDescription(string description)
    {
        if (IsSystem)
            return Result.Failure(
                RoleErrors.CannotModifySystemRole);

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure(
                RoleErrors.DescriptionRequired);

        Description = description.Trim();

        return Result.Success();
    }

    public Result Activate()
    {
        if (IsActive)
            return Result.Failure(
                RoleErrors.AlreadyActivated);

        IsActive = true;

        return Result.Success();
    }

    public Result Deactivate()
    {
        if (IsSystem)
            return Result.Failure(
                RoleErrors.CannotDeactivateSystemRole);

        if (!IsActive)
            return Result.Failure(
                RoleErrors.AlreadyDeactivated);

        IsActive = false;

        return Result.Success();
    }

    public Result AssignPermission(
        Permission permission,
        Guid? assignedBy = null)
    {
        if (_rolePermissions.Any(x => x.PermissionId == permission.Id))
            return Result.Failure(
                RoleErrors.PermissionAlreadyAssigned);

        _rolePermissions.Add(
            RolePermission.Create(
                Id,
                permission.Id,
                assignedBy));

        return Result.Success();
    }

    public Result RemovePermission(Guid permissionId)
    {
        if (IsSystem)
            return Result.Failure(
                RoleErrors.CannotModifySystemRole);

        var permission = _rolePermissions
            .FirstOrDefault(x => x.PermissionId == permissionId);

        if (permission is null)
            return Result.Failure(
                RoleErrors.PermissionNotAssigned);

        _rolePermissions.Remove(permission);

        return Result.Success();
    }

    public bool HasPermission(Guid permissionId)
    {
        return _rolePermissions.Any(x =>
            x.PermissionId == permissionId);
    }

    public bool HasHigherPriorityThan(Role role)
    {
        return Priority > role.Priority;
    }

    public bool CanBeModified()
    {
        return !IsSystem;
    }
}