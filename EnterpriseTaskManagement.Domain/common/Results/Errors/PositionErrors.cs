using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class PositionErrors
{
    public static readonly Error NotFound =
        new("Position.NotFound", "Không tìm thấy chức vụ.", ErrorType.NotFound);

    public static readonly Error HasAssociatedEmployees =
        new("Position.HasAssociatedEmployees", "Không thể xóa chức vụ vì vẫn còn nhân viên đang giữ chức vụ này.", ErrorType.Conflict);

    public static readonly Error CodeRequired =
        new("Position.Code.Required", "Vui lòng nhập mã chức vụ.", ErrorType.Validation);

    public static readonly Error CodeTooLong =
        new("Position.Code.TooLong", "Mã chức vụ không được vượt quá 50 ký tự.", ErrorType.Validation);

    public static readonly Error CodeInvalid =
        new("Position.Code.Invalid", "Mã chức vụ chỉ được chứa chữ in hoa không dấu, chữ số và dấu gạch dưới (_).", ErrorType.Validation);

    public static readonly Error CodeAlreadyExists =
        new("Position.Code.AlreadyExists", "Mã chức vụ này đã tồn tại.", ErrorType.Conflict);

    public static readonly Error NameRequired =
        new("Position.Name.Required", "Vui lòng nhập tên chức vụ.", ErrorType.Validation);

    public static readonly Error NameTooLong =
        new("Position.Name.TooLong", "Tên chức vụ không được vượt quá 150 ký tự.", ErrorType.Validation);

    public static readonly Error DescriptionTooLong =
        new("Position.Description.TooLong", "Mô tả chức vụ không được vượt quá 500 ký tự.", ErrorType.Validation);

    public static readonly Error InvalidLevel =
        new("Position.Level.Invalid", "Cấp bậc chức vụ phải nằm trong khoảng từ 1 đến 5.", ErrorType.Validation);

    public static readonly Error AlreadyActive =
        new("Position.AlreadyActive", "Chức vụ này hiện đang hoạt động.", ErrorType.Validation);

    public static readonly Error AlreadyInactive =
        new("Position.AlreadyInactive", "Chức vụ này đã được ngừng kích hoạt trước đó.", ErrorType.Validation);

    public static readonly Error HasEmployees =
        new("Position.HasEmployees", "Không thể ngừng sử dụng chức vụ khi vẫn còn nhân viên đang giữ chức vụ này.", ErrorType.Conflict);
}
