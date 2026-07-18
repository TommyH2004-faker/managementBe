using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class RoleErrors
{
    public static readonly Error NotFound =
        new(
            "Role.NotFound",
            "Role was not found.");
    public static readonly Error DescriptionRequired =
        new(
            "Role.Description.Required",
            "Role description is required.");
    public static readonly Error InvalidPriority =
        new(
            "Role.Priority.Invalid",
            "Role priority is invalid.");
    public static readonly Error PriorityRequired =
        new(
            "Role.Priority.Required",
            "Role priority is required.");
    public static readonly Error CodeRequired =
        new(
            "Role.Code.Required",
            "Role code is required.");

    public static readonly Error DisplayNameRequired =
        new(
            "Role.DisplayName.Required",
            "Role display name is required.");

    public static readonly Error AlreadyExists =
        new(
            "Role.AlreadyExists",
            "Role already exists.");

    public static readonly Error AlreadyActivated =
        new(
            "Role.AlreadyActivated",
            "Role is already activated.");

    public static readonly Error AlreadyDeactivated =
        new(
            "Role.AlreadyDeactivated",
            "Role is already deactivated.");

    public static readonly Error CannotDeactivateSystemRole =
        new(
            "Role.System.Deactivate",
            "System role cannot be deactivated.");

    public static readonly Error CannotModifySystemRole =
        new(
            "Role.System.Modify",
            "System role cannot be modified.");

    public static readonly Error PermissionAlreadyAssigned =
        new(
            "Role.Permission.AlreadyAssigned",
            "Permission has already been assigned.");

    public static readonly Error PermissionNotAssigned =
        new(
            "Role.Permission.NotAssigned",
            "Permission is not assigned to this role.");
    public static readonly Error CannotRenameSystemRole =
        new(
            "Role.System.Rename",
            "System role cannot be renamed.");
}