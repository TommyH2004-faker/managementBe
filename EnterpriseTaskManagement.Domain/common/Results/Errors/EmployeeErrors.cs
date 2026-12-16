using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class EmployeeErrors
{
    public static readonly Error NotFound =
        new("Employee.NotFound", "Không tìm thấy hồ sơ nhân viên.", ErrorType.NotFound);

    public static readonly Error EmployeeCodeRequired =
        new("Employee.Code.Required", "Vui lòng nhập mã nhân viên.", ErrorType.Validation);

    public static readonly Error EmployeeCodeAlreadyExists =
        new("Employee.Code.AlreadyExists", "Mã nhân viên này đã tồn tại trong hệ thống.", ErrorType.Conflict);

    public static readonly Error EmailAlreadyExists =
        new("Employee.Email.AlreadyExists", "Email nhân viên này đã tồn tại trong hệ thống.", ErrorType.Conflict);

    public static readonly Error FullNameRequired =
        new("Employee.FullName.Required", "Vui lòng nhập họ và tên nhân viên.", ErrorType.Validation);

    public static readonly Error DepartmentRequired =
        new("Employee.Department.Required", "Vui lòng chọn phòng ban.", ErrorType.Validation);

    public static readonly Error DepartmentNotFound =
        new("Employee.Department.NotFound", "Không tìm thấy phòng ban đã chọn.", ErrorType.NotFound);

    public static readonly Error DepartmentInactive =
        new("Employee.Department.Inactive", "Phòng ban đã ngừng hoạt động. Vui lòng chọn phòng ban khác.", ErrorType.Validation);

    public static readonly Error PositionRequired =
        new("Employee.Position.Required", "Vui lòng chọn chức vụ.", ErrorType.Validation);

    public static readonly Error PositionNotFound =
        new("Employee.Position.NotFound", "Không tìm thấy chức vụ đã chọn.", ErrorType.NotFound);

    public static readonly Error PositionInactive =
        new("Employee.Position.Inactive", "Chức vụ đã ngừng hoạt động. Vui lòng chọn chức vụ khác.", ErrorType.Validation);

    public static readonly Error AccountLocked =
        new("Employee.Account.Locked", "Tài khoản gắn với email này đang bị khóa, không thể liên kết hồ sơ nhân sự.", ErrorType.Validation);

    public static readonly Error UserAlreadyOnboarded =
        new("Employee.UserAlreadyOnboarded", "Tài khoản này đã được duyệt và gắn hồ sơ nhân viên trong hệ thống rồi.", ErrorType.Conflict);

    public static readonly Error HasManagedDepartments =
        new("Employee.HasManagedDepartments", "Không thể xóa nhân viên đang là trưởng phòng. Vui lòng bàn giao vị trí quản lý phòng ban trước.", ErrorType.Validation);

    public static readonly Error HasManagedProjects =
        new("Employee.HasManagedProjects", "Không thể xóa nhân viên đang là quản lý dự án. Vui lòng bàn giao dự án trước.", ErrorType.Validation);
}
