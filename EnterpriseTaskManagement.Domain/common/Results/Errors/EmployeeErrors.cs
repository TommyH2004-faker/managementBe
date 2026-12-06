using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class EmployeeErrors
{
    public static readonly Error NotFound =
        new("Employee.NotFound", "Employee was not found.", ErrorType.NotFound);

    public static readonly Error EmployeeCodeRequired =
        new("Employee.Code.Required", "Employee code is required.", ErrorType.Validation);

    public static readonly Error EmployeeCodeAlreadyExists =
        new("Employee.Code.AlreadyExists", "Employee code already exists.", ErrorType.Conflict);

    public static readonly Error EmailAlreadyExists =
        new("Employee.Email.AlreadyExists", "Employee email already exists.", ErrorType.Conflict);

    public static readonly Error FullNameRequired =
        new("Employee.FullName.Required", "Employee full name is required.", ErrorType.Validation);

    public static readonly Error DepartmentRequired =
        new("Employee.Department.Required", "Department is required.", ErrorType.Validation);

    public static readonly Error DepartmentNotFound =
        new("Employee.Department.NotFound", "Department was not found.", ErrorType.NotFound);

    public static readonly Error DepartmentInactive =
        new("Employee.Department.Inactive", "Department is inactive.", ErrorType.Validation);

    public static readonly Error PositionRequired =
        new("Employee.Position.Required", "Position is required.", ErrorType.Validation);

    public static readonly Error PositionNotFound =
        new("Employee.Position.NotFound", "Position was not found.", ErrorType.NotFound);

    public static readonly Error PositionInactive =
        new("Employee.Position.Inactive", "Position is inactive.", ErrorType.Validation);

    public static readonly Error AccountLocked =
        new("Employee.Account.Locked", "Tài khoản gắn với email này đang bị khóa, không thể liên kết hồ sơ nhân sự.", ErrorType.Validation);

    public static readonly Error HasManagedDepartments =
        new("Employee.HasManagedDepartments", "Không thể xóa nhân viên đang là trưởng phòng. Vui lòng bàn giao vị trí quản lý phòng ban trước.", ErrorType.Validation);

    public static readonly Error HasManagedProjects =
        new("Employee.HasManagedProjects", "Không thể xóa nhân viên đang là quản lý dự án. Vui lòng bàn giao dự án trước.", ErrorType.Validation);
}