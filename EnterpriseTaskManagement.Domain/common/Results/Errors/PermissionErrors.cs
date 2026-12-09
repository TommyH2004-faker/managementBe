using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class PermissionErrors
{
    public static readonly Error NotFound =
        new(
            "Permission.NotFound",
            "Không tìm thấy quyền hạn.", ErrorType.NotFound);

    public static readonly Error DisplayNameRequired =
        new(
            "Permission.DisplayName.Required",
            "Vui lòng nhập tên hiển thị của quyền hạn.", ErrorType.Validation);

    public static readonly Error DescriptionRequired =
        new(
            "Permission.Description.Required",
            "Vui lòng nhập mô tả quyền hạn.", ErrorType.Validation);

    public static readonly Error ModuleRequired =
        new(
            "Permission.Module.Required",
            "Vui lòng chọn phân hệ áp dụng quyền.", ErrorType.Validation);

    public static readonly Error ActionRequired =
        new(
            "Permission.Action.Required",
            "Vui lòng chọn hành động cho quyền hạn.", ErrorType.Validation);

    public static readonly Error CodeRequired =
        new(
            "Permission.Code.Required",
            "Vui lòng nhập mã quyền.", ErrorType.Validation);

    public static readonly Error CodeInvalid =
        new(
            "Permission.Code.Invalid",
            "Mã quyền không hợp lệ.", ErrorType.Validation);

    public static readonly Error CodeAlreadyExists =
        new(
            "Permission.Code.AlreadyExists",
            "Mã quyền này đã tồn tại.", ErrorType.Conflict);

    public static readonly Error AlreadyExists =
        new(
            "Permission.AlreadyExists",
            "Quyền hạn này đã tồn tại.", ErrorType.Conflict);

    public static readonly Error AlreadyActivated =
        new(
            "Permission.AlreadyActivated",
            "Quyền hạn này đang được kích hoạt.", ErrorType.Validation);

    public static readonly Error AlreadyDeactivated =
        new(
            "Permission.AlreadyDeactivated",
            "Quyền hạn này đã bị vô hiệu hóa trước đó.", ErrorType.Validation);

    public static readonly Error CannotDeactivateSystemPermission =
        new(
            "Permission.System.Deactivate",
            "Không thể vô hiệu hóa quyền mặc định của hệ thống.", ErrorType.Validation);

    public static readonly Error CannotRenameSystemPermission =
        new(
            "Permission.System.Rename",
            "Không thể đổi tên quyền mặc định của hệ thống.", ErrorType.Validation);

    public static readonly Error CannotModifySystemPermission =
        new(
            "Permission.System.Modify",
            "Không thể chỉnh sửa quyền mặc định của hệ thống.", ErrorType.Validation);
}
