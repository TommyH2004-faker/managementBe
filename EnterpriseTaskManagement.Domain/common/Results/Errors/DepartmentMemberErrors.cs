using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class DepartmentMemberErrors
{
    public static readonly Error InvalidDepartmentId =
        new(
            "DepartmentMember.InvalidDepartmentId",
            "Mã phòng ban không hợp lệ.",
            ErrorType.Validation);

    public static readonly Error InvalidUserId =
        new(
            "DepartmentMember.InvalidUserId",
            "Mã người dùng không hợp lệ.",
            ErrorType.Validation);

    public static readonly Error MemberNotFound =
        new(
            "DepartmentMember.NotFound",
            "Thành viên không tồn tại trong phòng ban này.",
            ErrorType.NotFound);

    public static readonly Error MemberAlreadyExists =
        new(
            "DepartmentMember.AlreadyExists",
            "Người dùng đã là thành viên đang hoạt động của phòng ban này.",
            ErrorType.Conflict);

    public static readonly Error CannotRemoveLastHead =
        new(
            "DepartmentMember.CannotRemoveLastHead",
            "Không thể xóa Trưởng phòng duy nhất của phòng ban.",
            ErrorType.Validation);

    public static readonly Error UserNotFound =
        new(
            "DepartmentMember.UserNotFound",
            "Không tìm thấy tài khoản người dùng tương ứng.",
            ErrorType.NotFound);

    public static readonly Error EmployeeProfileNotFound =
        new(
            "DepartmentMember.EmployeeProfileNotFound",
            "Không tìm thấy hồ sơ nhân viên tương ứng.",
            ErrorType.NotFound);

    public static readonly Error NotAuthorized =
        new(
            "DepartmentMember.NotAuthorized",
            "Bạn không có quyền quản lý phòng ban này.",
            ErrorType.Forbidden);

    public static readonly Error DepartmentInactive =
        new(
            "DepartmentMember.DepartmentInactive",
            "Phòng ban đã ngừng hoạt động, không thể thêm thành viên.",
            ErrorType.Validation);
}

