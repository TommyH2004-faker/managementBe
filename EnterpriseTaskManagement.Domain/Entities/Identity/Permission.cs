
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;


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
    PermissionCode code,
    string module,
    string action,
    string displayName,
    string description)
{
    Code = code;
    Module = module;
    Action = action;
    DisplayName = displayName.Trim();
    Description = description?.Trim() ?? string.Empty;
}

    /// <summary>
    /// Permission code.
    /// Example: USER.CREATE
    /// </summary>
    public PermissionCode Code { get; private set; } = default!;

    /// <summary>
    /// Permission module.
    /// </summary>
    public string Module { get; private set; } = default!;

    /// <summary>
    /// Permission action.
    /// </summary>
    public string Action { get; private set; } = default!;

    /// <summary>
    /// Friendly display name.
    /// </summary>
    public string DisplayName { get; private set; } = default!;

    /// <summary>
    /// Description.
    /// </summary>
    public string Description { get; private set; } = string.Empty;

  

    public IReadOnlyCollection<RolePermission> RolePermissions
        => _rolePermissions.AsReadOnly();

        public static Result<Permission> Create(
        string code,
        string module,
        string action,
        string displayName,
        string description)
    {
        var codeResult = PermissionCode.Create(code);

        if (codeResult.IsFailure)
            return Result.Failure<Permission>(
                codeResult.Error);

        if (string.IsNullOrWhiteSpace(module))
            return Result.Failure<Permission>(
                PermissionErrors.ModuleRequired);

        if (string.IsNullOrWhiteSpace(action))
            return Result.Failure<Permission>(
                PermissionErrors.ActionRequired);

        if (string.IsNullOrWhiteSpace(displayName))
            return Result.Failure<Permission>(
                PermissionErrors.DisplayNameRequired);

        var permission = new Permission(
            codeResult.Value!,
            module.Trim().ToUpperInvariant(),
            action.Trim().ToUpperInvariant(),
            displayName.Trim(),
            description?.Trim() ?? string.Empty);

        return Result.Success(permission);
    }
    public Result Update(
        Guid id,
        string module,
        string action,
        string displayName,
        string description)
    {
        if (string.IsNullOrWhiteSpace(module))
            return Result.Failure(
                PermissionErrors.ModuleRequired);

        if (string.IsNullOrWhiteSpace(action))
            return Result.Failure(
                PermissionErrors.ActionRequired);

        if (string.IsNullOrWhiteSpace(displayName))
            return Result.Failure(
                PermissionErrors.DisplayNameRequired);

        Module = module.Trim().ToUpperInvariant();
        Action = action.Trim().ToUpperInvariant();
        DisplayName = displayName.Trim();
        Description = description?.Trim() ?? string.Empty;

        return Result.Success();
    }

    public Result Rename(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return Result.Failure(
                PermissionErrors.DisplayNameRequired);

        DisplayName = displayName.Trim();

        return Result.Success();
    }

    public Result ChangeDescription(string description)
    {
      
        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure(
                PermissionErrors.DescriptionRequired);

        Description = description.Trim();

        return Result.Success();
    }

  

   

    public bool BelongsToModule(string module)
        => Module == module;

    public bool IsAction(string action)
        => Action == action;

}