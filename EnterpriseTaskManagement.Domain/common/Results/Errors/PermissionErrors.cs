using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class PermissionErrors
{
    public static readonly Error NotFound =
        new(
            "Permission.NotFound",
            "Permission was not found.", ErrorType.NotFound);

    public static readonly Error DisplayNameRequired =
        new(
            "Permission.DisplayName.Required",
            "Permission display name is required.", ErrorType.Validation);

    public static readonly Error DescriptionRequired =
        new(
            "Permission.Description.Required",
            "Permission description is required.", ErrorType.Validation);

    public static readonly Error ModuleRequired =
        new(
            "Permission.Module.Required",
            "Permission module is required.", ErrorType.Validation);

    public static readonly Error ActionRequired =
        new(
            "Permission.Action.Required",
            "Permission action is required.", ErrorType.Validation);
    public static readonly Error CodeRequired =
    new(
        "Permission.Code.Required",
        "Permission code is required.", ErrorType.Validation);
    public static readonly Error CodeInvalid =
        new(
            "Permission.Code.Invalid",
            "Permission code is invalid.", ErrorType.Validation);
    public static readonly Error CodeAlreadyExists =
        new(
            "Permission.Code.AlreadyExists",
            "Permission code already exists.", ErrorType.Conflict);
    public static readonly Error AlreadyExists =
        new(
            "Permission.AlreadyExists",
            "Permission already exists.", ErrorType.Conflict);

    public static readonly Error AlreadyActivated =
        new(
            "Permission.AlreadyActivated",
            "Permission is already activated.", ErrorType.Validation);

    public static readonly Error AlreadyDeactivated =
        new(
            "Permission.AlreadyDeactivated",
            "Permission is already deactivated.", ErrorType.Validation);

    public static readonly Error CannotDeactivateSystemPermission =
        new(
            "Permission.System.Deactivate",
            "System permission cannot be deactivated.", ErrorType.Validation);

    public static readonly Error CannotRenameSystemPermission =
        new(
            "Permission.System.Rename",
            "System permission cannot be renamed.", ErrorType.Validation);

    public static readonly Error CannotModifySystemPermission =
        new(
            "Permission.System.Modify",
            "System permission cannot be modified.", ErrorType.Validation);
}