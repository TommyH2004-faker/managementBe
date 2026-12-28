using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class UserErrors
{
    // =========================================================
    // GENERAL
    // =========================================================

    public static readonly Error NotFound =
        new(
            "User.NotFound",
            "Không tìm thấy tài khoản người dùng.",
            ErrorType.NotFound);

    public static readonly Error InvalidCurrentPassword =
        new(
            "User.InvalidCurrentPassword",
            "Mật khẩu hiện tại không chính xác.",
            ErrorType.Validation);

    public static readonly Error NewPasswordSameAsCurrent =
        new(
            "User.NewPasswordSameAsCurrent",
            "Mật khẩu mới không được giống mật khẩu hiện tại.",
            ErrorType.Validation);

    public static readonly Error InvalidOrExpiredResetToken =
        new(
            "User.ResetToken.InvalidOrExpired",
            "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.",
            ErrorType.Validation);

    // =========================================================
    // VALIDATION
    // =========================================================
    public static readonly Error EmailAlreadyVerified =
        new(
            "User.Email.AlreadyVerified",
            "Email này đã được xác thực trước đó.",
            ErrorType.Validation);

    public static readonly Error EmailVerificationExpired =
        new(
            "User.EmailVerification.Expired",
            "Liên kết xác thực email đã hết hạn. Vui lòng yêu cầu gửi lại email mới.",
            ErrorType.Validation);

    public static readonly Error UsernameRequired =
        new(
            "User.Username.Required",
            "Vui lòng nhập tên đăng nhập.",
            ErrorType.Validation);

    public static readonly Error UsernameTooLong =
        new(
            "User.Username.TooLong",
            "Tên đăng nhập quá dài.",
            ErrorType.Validation);

    public static readonly Error PasswordRequired =
        new(
            "User.Password.Required",
            "Vui lòng nhập mật khẩu.",
            ErrorType.Validation);

    public static readonly Error PasswordTooShort =
        new(
            "User.Password.TooShort",
            "Mật khẩu quá ngắn.",
            ErrorType.Validation);

    public static readonly Error EmailRequired =
        new(
            "User.Email.Required",
            "Vui lòng nhập địa chỉ email.",
            ErrorType.Validation);

    public static readonly Error InvalidEmail =
        new(
            "User.Email.Invalid",
            "Địa chỉ email không đúng định dạng.",
            ErrorType.Validation);

    // =========================================================
    // AUTHENTICATION
    // =========================================================

    public static readonly Error InvalidCredentials =
        new(
            "User.InvalidCredentials",
            "Tên đăng nhập hoặc mật khẩu không chính xác.",
            ErrorType.Authentication);

    // =========================================================
    // ACCOUNT STATUS
    // =========================================================

    public static readonly Error UserInactive =
        new(
            "User.Inactive",
            "Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên để được hỗ trợ mở lại.",
            ErrorType.Forbidden);

    public static readonly Error UserDeleted =
        new(
            "User.Deleted",
            "Tài khoản của bạn đã bị xóa. Vui lòng liên hệ quản trị viên để được hỗ trợ mở lại.",
            ErrorType.Forbidden);

    public static readonly Error EmailUnverified =
        new(
            "User.Email.Unverified",
            "Tài khoản chưa xác thực email. Vui lòng kiểm tra hộp thư hoặc yêu cầu gửi lại email xác thực.",
            ErrorType.Forbidden);

    public static readonly Error AccountLocked =
        new(
            "User.AccountLocked",
            "Tài khoản của bạn đang bị khóa. Vui lòng liên hệ quản trị viên để được hỗ trợ mở lại.",
            ErrorType.Forbidden);

    public static readonly Error AlreadyLocked =
        new(
            "User.AlreadyLocked",
            "Tài khoản này đã bị khóa trước đó.",
            ErrorType.Validation);

    public static readonly Error AlreadyUnlocked =
        new(
            "User.AlreadyUnlocked",
            "Tài khoản này hiện đang hoạt động bình thường.",
            ErrorType.Validation);

    // =========================================================
    // CONFLICT
    // =========================================================

    public static readonly Error EmailAlreadyExists =
        new(
            "User.Email.AlreadyExists",
            "Địa chỉ email này đã được sử dụng.",
            ErrorType.Conflict);

    public static readonly Error UsernameAlreadyExists =
        new(
            "User.Username.AlreadyExists",
            "Tên đăng nhập này đã tồn tại.",
            ErrorType.Conflict);

    // =========================================================
    // EMAIL
    // =========================================================

    public static readonly Error EmailNotConfirmed =
        new(
            "User.Email.NotConfirmed",
            "Email chưa được xác nhận.",
            ErrorType.Validation);

    // =========================================================
    // ROLE
    // =========================================================

    public static readonly Error RoleAlreadyAssigned =
        new(
            "User.Role.AlreadyAssigned",
            "Người dùng đã được gán vai trò này rồi.",
            ErrorType.Validation);

    public static readonly Error RoleNotAssigned =
        new(
            "User.Role.NotAssigned",
            "Người dùng chưa được gán vai trò này.",
            ErrorType.Validation);
}
