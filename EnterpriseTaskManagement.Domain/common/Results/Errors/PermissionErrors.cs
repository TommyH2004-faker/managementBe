using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class PermissionErrors
{
    public static readonly Error NotFound =
        new(
            "Permission.NotFound",
            "Permission was not found.");

    public static readonly Error DisplayNameRequired =
        new(
            "Permission.DisplayName.Required",
            "Permission display name is required.");

    public static readonly Error DescriptionRequired =
        new(
            "Permission.Description.Required",
            "Permission description is required.");

    public static readonly Error ModuleRequired =
        new(
            "Permission.Module.Required",
            "Permission module is required.");

    public static readonly Error ActionRequired =
        new(
            "Permission.Action.Required",
            "Permission action is required.");
    public static readonly Error CodeRequired =
    new(
        "Permission.Code.Required",
        "Permission code is required.");
    public static readonly Error CodeInvalid =
        new(
            "Permission.Code.Invalid",
            "Permission code is invalid.");

    public static readonly Error AlreadyExists =
        new(
            "Permission.AlreadyExists",
            "Permission already exists.");

    public static readonly Error AlreadyActivated =
        new(
            "Permission.AlreadyActivated",
            "Permission is already activated.");

    public static readonly Error AlreadyDeactivated =
        new(
            "Permission.AlreadyDeactivated",
            "Permission is already deactivated.");

    public static readonly Error CannotDeactivateSystemPermission =
        new(
            "Permission.System.Deactivate",
            "System permission cannot be deactivated.");

    public static readonly Error CannotRenameSystemPermission =
        new(
            "Permission.System.Rename",
            "System permission cannot be renamed.");

    public static readonly Error CannotModifySystemPermission =
        new(
            "Permission.System.Modify",
            "System permission cannot be modified.");
}