using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class RoleErrors
{
    public static readonly Error NotFound =
        new(
            "Role.NotFound",
            "Role was not found.", ErrorType.NotFound);
    public static readonly Error DescriptionRequired =
        new(
            "Role.Description.Required",
            "Role description is required.", ErrorType.Validation);
    public static readonly Error InvalidPriority =
        new(
            "Role.Priority.Invalid",
            "Role priority is invalid.", ErrorType.Validation);
    public static readonly Error PriorityRequired =
        new(
            "Role.Priority.Required",
            "Role priority is required.", ErrorType.Validation);
    public static readonly Error CodeRequired =
        new(
            "Role.Code.Required",
            "Role code is required.", ErrorType.Validation);
    public static readonly Error NameAlreadyExists =
        new(
            "Role.Name.AlreadyExists",
            "Role name already exists.", ErrorType.Conflict);
    public static readonly Error CodeAlreadyExists =
        new(
            "Role.Code.AlreadyExists",
            "Role code already exists.", ErrorType.Conflict);
    public static readonly Error DisplayNameRequired =
        new(
            "Role.DisplayName.Required",
            "Role display name is required.", ErrorType.Validation);

    public static readonly Error AlreadyExists =
        new(
            "Role.AlreadyExists",
            "Role already exists.", ErrorType.Conflict);

    public static readonly Error AlreadyActivated =
        new(
            "Role.AlreadyActivated",
            "Role is already activated.", ErrorType.Conflict);

    public static readonly Error AlreadyDeactivated =
        new(
            "Role.AlreadyDeactivated",
            "Role is already deactivated.", ErrorType.Conflict);

    public static readonly Error CannotDeactivateSystemRole =
        new(
            "Role.System.Deactivate",
            "System role cannot be deactivated.", ErrorType.Forbidden);

    public static readonly Error CannotModifySystemRole =
        new(
            "Role.System.Modify",
            "Không thể chỉnh sửa vai trò hệ thống mặc định.", ErrorType.Forbidden);

    public static readonly Error CannotDeleteSystemRole =
        new(
            "Role.System.Delete",
            "Không thể xóa vai trò hệ thống mặc định.", ErrorType.Forbidden);

    public static readonly Error CannotModifySystemRolePermissions =
        new(
            "Role.System.Permissions",
            "Không thể thay đổi quyền của vai trò hệ thống mặc định.", ErrorType.Forbidden);

    public static readonly Error RoleInUse =
        new(
            "Role.InUse",
            "Không thể xóa vai trò đang được gán cho người dùng. Vui lòng chuyển vai trò của người dùng trước.", ErrorType.Conflict);

    public static readonly Error CannotGrantExceedingPermissions =
        new(
            "Role.Permission.ExceedsCallerScope",
            "Không thể cấp quyền vượt quá phạm vi quyền hạn hiện có của tài khoản.", ErrorType.Forbidden);

    public static readonly Error PermissionAlreadyAssigned =
        new(
            "Role.Permission.AlreadyAssigned",
            "Permission has already been assigned.", ErrorType.Conflict);

    public static readonly Error PermissionNotAssigned =
        new(
            "Role.Permission.NotAssigned",
            "Permission is not assigned to this role.", ErrorType.NotFound);
    public static readonly Error CannotRenameSystemRole =
        new(
            "Role.System.Rename",
            "System role cannot be renamed.", ErrorType.Forbidden);
}