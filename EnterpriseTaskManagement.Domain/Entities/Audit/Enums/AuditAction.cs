namespace EnterpriseTaskManagement.Domain.Entities.Audit.Enums;

/// <summary>
/// Hành động thực hiện.
/// </summary>
public enum AuditAction
{
    Create = 1,

    Update = 2,

    Delete = 3,

    Restore = 4,

    Login = 5,

    Logout = 6,

    ChangePassword = 7,

    ResetPassword = 8,

    Assign = 9,

    Approve = 10,

    Reject = 11,

    Export = 12,

    Import = 13
}