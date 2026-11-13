using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;
public static class DepartmentError
{
    public static readonly Error NotFound =
        new(
            "Department.NotFound",
            "Department was not found.",
            ErrorType.NotFound);
    public static readonly Error CodeAlreadyExists =
        new(
            "Department.Code.AlreadyExists",
            "Department code already exists.",
            ErrorType.Conflict);
    public static readonly Error NameRequired =
        new(
            "Department.Name.Required",
            "Department name is required.",
            ErrorType.Validation);
    public static readonly Error NameTooLong =
        new(
            "Department.Name.TooLong",
            "Department name is too long.",
            ErrorType.Validation);
    public static readonly Error NameAlreadyExists =
        new(
            "Department.Name.AlreadyExists",
            "Department name already exists.",
            ErrorType.Conflict);

    public static readonly Error Inactive =
        new(
            "Department.Inactive",
            "Phòng ban đã ngừng hoạt động, không thể thực hiện thao tác.",
            ErrorType.Validation);
}