using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity.Enums;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents a permission in the authorization system.
/// Examples:
/// USER.CREATE
/// PROJECT.DELETE
/// TASK.UPDATE
/// </summary>
public sealed class Permission : AuditableEntity
{
    private readonly List<RolePermission> _rolePermissions = new();

    private Permission()
    {
    }

    private Permission(
        PermissionModule module,
        PermissionAction action,
        string displayName,
        string description,
        bool isSystem)
    {
        Module = module;
        Action = action;

        Code = PermissionCode.From(module, action);

        DisplayName = displayName.Trim();
        Description = description.Trim();

        IsSystem = isSystem;
        IsActive = true;
    }

    /// <summary>
    /// Permission code.
    /// Example: USER.CREATE
    /// </summary>
    public PermissionCode Code { get; private set; } = default!;

    /// <summary>
    /// Permission module.
    /// </summary>
    public PermissionModule Module { get; private set; }

    /// <summary>
    /// Permission action.
    /// </summary>
    public PermissionAction Action { get; private set; }

    /// <summary>
    /// Friendly display name.
    /// </summary>
    public string DisplayName { get; private set; } = default!;

    /// <summary>
    /// Description.
    /// </summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    /// Indicates whether this permission is built-in.
    /// </summary>
    public bool IsSystem { get; private set; }

    /// <summary>
    /// Indicates whether permission is active.
    /// </summary>
    public bool IsActive { get; private set; }

    public IReadOnlyCollection<RolePermission> RolePermissions
        => _rolePermissions.AsReadOnly();

    public static Result<Permission> Create(
        PermissionModule module,
        PermissionAction action,
        string displayName,
        string description,
        bool isSystem = true)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return Result.Failure<Permission>(
                PermissionErrors.DisplayNameRequired);

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure<Permission>(
                PermissionErrors.DescriptionRequired);

        var permission = new Permission(
            module,
            action,
            displayName,
            description,
            isSystem);

        return Result.Success(permission);
    }

    public Result Rename(string displayName)
    {
        if (IsSystem)
            return Result.Failure(
                PermissionErrors.CannotRenameSystemPermission);

        if (string.IsNullOrWhiteSpace(displayName))
            return Result.Failure(
                PermissionErrors.DisplayNameRequired);

        DisplayName = displayName.Trim();

        return Result.Success();
    }

    public Result ChangeDescription(string description)
    {
        if (IsSystem)
            return Result.Failure(
                PermissionErrors.CannotModifySystemPermission);

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure(
                PermissionErrors.DescriptionRequired);

        Description = description.Trim();

        return Result.Success();
    }

    public Result Activate()
    {
        if (IsActive)
            return Result.Failure(
                PermissionErrors.AlreadyActivated);

        IsActive = true;

        return Result.Success();
    }

    public Result Deactivate()
    {
        if (IsSystem)
            return Result.Failure(
                PermissionErrors.CannotDeactivateSystemPermission);

        if (!IsActive)
            return Result.Failure(
                PermissionErrors.AlreadyDeactivated);

        IsActive = false;

        return Result.Success();
    }

    public bool BelongsToModule(PermissionModule module)
        => Module == module;

    public bool IsAction(PermissionAction action)
        => Action == action;

}