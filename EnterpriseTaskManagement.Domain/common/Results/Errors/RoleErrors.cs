using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class RoleErrors
{
    public static readonly Error NotFound =
        new(
            "Role.NotFound",
            "Không tìm thấy vai trò.", ErrorType.NotFound);

    public static readonly Error DescriptionRequired =
        new(
            "Role.Description.Required",
            "Vui lòng nhập mô tả vai trò.", ErrorType.Validation);

    public static readonly Error InvalidPriority =
        new(
            "Role.Priority.Invalid",
            "Độ ưu tiên của vai trò không hợp lệ.", ErrorType.Validation);

    public static readonly Error PriorityRequired =
        new(
            "Role.Priority.Required",
            "Vui lòng nhập độ ưu tiên của vai trò.", ErrorType.Validation);

    public static readonly Error CodeRequired =
        new(
            "Role.Code.Required",
            "Vui lòng nhập mã vai trò.", ErrorType.Validation);

    public static readonly Error NameAlreadyExists =
        new(
            "Role.Name.AlreadyExists",
            "Tên vai trò này đã tồn tại.", ErrorType.Conflict);

    public static readonly Error CodeAlreadyExists =
        new(
            "Role.Code.AlreadyExists",
            "Mã vai trò này đã tồn tại.", ErrorType.Conflict);

    public static readonly Error DisplayNameRequired =
        new(
            "Role.DisplayName.Required",
            "Vui lòng nhập tên hiển thị của vai trò.", ErrorType.Validation);

    public static readonly Error AlreadyExists =
        new(
            "Role.AlreadyExists",
            "Vai trò này đã tồn tại.", ErrorType.Conflict);

    public static readonly Error AlreadyActivated =
        new(
            "Role.AlreadyActivated",
            "Vai trò này đang được kích hoạt.", ErrorType.Conflict);

    public static readonly Error AlreadyDeactivated =
        new(
            "Role.AlreadyDeactivated",
            "Vai trò này đã bị vô hiệu hóa trước đó.", ErrorType.Conflict);

    public static readonly Error CannotDeactivateSystemRole =
        new(
            "Role.System.Deactivate",
            "Không thể vô hiệu hóa vai trò mặc định của hệ thống.", ErrorType.Forbidden);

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
            "Quyền này đã được gán cho vai trò.", ErrorType.Conflict);

    public static readonly Error PermissionNotAssigned =
        new(
            "Role.Permission.NotAssigned",
            "Quyền này chưa được gán cho vai trò.", ErrorType.NotFound);

    public static readonly Error CannotRenameSystemRole =
        new(
            "Role.System.Rename",
            "Không thể đổi tên vai trò mặc định của hệ thống.", ErrorType.Forbidden);
}
