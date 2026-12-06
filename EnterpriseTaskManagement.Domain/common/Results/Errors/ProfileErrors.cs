using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class ProfileErrors
{
    public static readonly Error RequiredFieldsMissing =
        new("Profile.RequiredFields.Missing", "Email, họ và tên không được để trống.", ErrorType.Validation);

    public static readonly Error InvalidGender =
        new("Profile.Gender.Invalid", "Giới tính không hợp lệ.", ErrorType.Validation);

    public static readonly Error InvalidDateOfBirth =
        new("Profile.DateOfBirth.Invalid", "Ngày sinh không được ở tương lai.", ErrorType.Validation);

    public static readonly Error EmailAlreadyExists =
        new("Profile.Email.AlreadyExists", "Email này đã được tài khoản khác sử dụng.", ErrorType.Conflict);

    public static readonly Error EmployeeEmailAlreadyExists =
        new("Profile.EmployeeEmail.AlreadyExists", "Email này đã tồn tại trong hồ sơ nhân viên khác.", ErrorType.Conflict);

    public static readonly Error PhoneAlreadyExists =
        new("Profile.Phone.AlreadyExists", "Số điện thoại này đã được tài khoản khác sử dụng.", ErrorType.Conflict);

    public static readonly Error InvalidEmailFormat =
        new("Profile.Email.InvalidFormat", "Địa chỉ Email không đúng định dạng (ví dụ hợp lệ: ten@gmail.com).", ErrorType.Validation);

    public static readonly Error InvalidPhoneFormat =
        new("Profile.Phone.InvalidFormat", "Số điện thoại không hợp lệ (gồm 10 số bắt đầu bằng 03, 05, 07, 08, 09 hoặc +84).", ErrorType.Validation);
}