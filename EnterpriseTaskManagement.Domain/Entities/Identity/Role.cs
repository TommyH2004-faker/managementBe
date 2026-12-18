
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;


namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents a security role.
/// Aggregate Root.
/// </summary>
public sealed class Role : AggregateRoot
{
    private readonly List<RolePermission> _rolePermissions = new();
    public IReadOnlyCollection<RolePermission> RolePermissions =>
    _rolePermissions.AsReadOnly();
    private readonly List<UserRole> _userRoles = new();

    private Role()
    {
    }

    private Role(
        RoleCode code,
        string displayName,
        string description,
        DateTime createdAt,
        DateTime updatedAt 
       )
    {
        Code = code;
        DisplayName = displayName.Trim();
        Description = description.Trim();
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;

  
    }

    public RoleCode Code { get; private set; } = default!;

    public string DisplayName { get; private set; } = default!;

    public string Description { get; private set; } = string.Empty;

    public static readonly IReadOnlySet<string> SystemRoleCodes =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SUPER_ADMIN",
            "ORG_ADMIN",
            "HR",
            "EMPLOYEE"
        };

    public bool IsSystem => Code is not null && SystemRoleCodes.Contains(Code.Value);

    public IReadOnlyCollection<UserRole> UserRoles
        => _userRoles.AsReadOnly();

public static Result<Role> Create(
    RoleCode code,
    string displayName,
    string description)
{
    if (string.IsNullOrWhiteSpace(displayName))
        return Result.Failure<Role>(
            RoleErrors.DisplayNameRequired);

    if (string.IsNullOrWhiteSpace(description))
        return Result.Failure<Role>(
            RoleErrors.DescriptionRequired);

    var now = DateTime.UtcNow;

    var role = new Role(
        code,
        displayName,
        description,
        now,
        now);

    return Result.Success(role);
}

    public Result Update(
        RoleCode code,
        string displayName,
        string description)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return Result.Failure(
                RoleErrors.DisplayNameRequired);

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure(
                RoleErrors.DescriptionRequired);

        Code = code;
        DisplayName = displayName.Trim();
        Description = description.Trim();

        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }
    public void ClearPermissions()
    {
        _rolePermissions.Clear();
    }

    public Result Rename(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return Result.Failure(
                RoleErrors.DisplayNameRequired);


        DisplayName = displayName.Trim();

        return Result.Success();
    }

    public Result ChangeDescription(string description)
    {
    
        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure(
                RoleErrors.DescriptionRequired);

        Description = description.Trim();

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



}