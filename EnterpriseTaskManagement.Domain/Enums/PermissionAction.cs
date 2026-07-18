namespace EnterpriseTaskManagement.Domain.Entities.Identity.Enums;

/// <summary>
/// Represents actions that can be performed on a module.
/// </summary>
public enum PermissionAction
{
    View = 1,

    Create = 2,

    Update = 3,

    Delete = 4,

    Assign = 5,

    Approve = 6,

    Archive = 7,

    Restore = 8,

    Export = 9,

    Import = 10,

    Manage = 11
}