using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class DepartmentError
{
    public static readonly Error NotFound =
        new(
            "Department.NotFound",
            "Không tìm thấy phòng ban.",
            ErrorType.NotFound);

    public static readonly Error CodeAlreadyExists =
        new(
            "Department.Code.AlreadyExists",
            "Mã phòng ban đã tồn tại.",
            ErrorType.Conflict);

    public static readonly Error NameRequired =
        new(
            "Department.Name.Required",
            "Vui lòng nhập tên phòng ban.",
            ErrorType.Validation);

    public static readonly Error NameTooLong =
        new(
            "Department.Name.TooLong",
            "Tên phòng ban quá dài.",
            ErrorType.Validation);

    public static readonly Error NameAlreadyExists =
        new(
            "Department.Name.AlreadyExists",
            "Tên phòng ban đã tồn tại.",
            ErrorType.Conflict);

    public static readonly Error Inactive =
        new(
            "Department.Inactive",
            "Phòng ban đã ngừng hoạt động, không thể thực hiện thao tác.",
            ErrorType.Validation);
}
