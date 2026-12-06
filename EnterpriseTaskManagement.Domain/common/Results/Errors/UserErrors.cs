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
            "User was not found.",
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
    // =========================================================
    // VALIDATION
    // =========================================================
    public static readonly Error EmailAlreadyVerified =
        new(
            "User.Email.AlreadyVerified",
            "Email has already been verified.",
            ErrorType.Validation);
    // EmailVerificationExpired
    public static readonly Error EmailVerificationExpired =
        new(
            "User.EmailVerification.Expired",
            "Email verification has expired.",
            ErrorType.Validation);
    public static readonly Error UsernameRequired =
        new(
            "User.Username.Required",
            "Username is required.",
            ErrorType.Validation);

    public static readonly Error UsernameTooLong =
        new(
            "User.Username.TooLong",
            "Username is too long.",
            ErrorType.Validation);

    public static readonly Error PasswordRequired =
        new(
            "User.Password.Required",
            "Password is required.",
            ErrorType.Validation);

    public static readonly Error PasswordTooShort =
        new(
            "User.Password.TooShort",
            "Password is too short.",
            ErrorType.Validation);

    public static readonly Error EmailRequired =
        new(
            "User.Email.Required",
            "Email is required.",
            ErrorType.Validation);

    public static readonly Error InvalidEmail =
        new(
            "User.Email.Invalid",
            "Email is invalid.",
            ErrorType.Validation);

    // =========================================================
    // AUTHENTICATION
    // =========================================================

    public static readonly Error InvalidCredentials =
        new(
            "User.InvalidCredentials",
            "Invalid username or password.",
            ErrorType.Authentication);

    // =========================================================
    // ACCOUNT STATUS
    // =========================================================

    public static readonly Error UserInactive =
        new(
            "User.Inactive",
            "User account is inactive.",
            ErrorType.Forbidden);

    public static readonly Error UserDeleted =
        new(
            "User.Deleted",
            "User account was deleted.",
            ErrorType.Authentication);

    public static readonly Error EmailUnverified =
        new(
            "User.Email.Unverified",
            "Email has not been verified.",
            ErrorType.Forbidden);

    public static readonly Error AccountLocked =
        new(
            "User.AccountLocked",
            "User account is locked.",
            ErrorType.Forbidden);

    public static readonly Error AlreadyLocked =
        new(
            "User.AlreadyLocked",
            "User account is already locked.",
            ErrorType.Validation);

    public static readonly Error AlreadyUnlocked =
        new(
            "User.AlreadyUnlocked",
            "User account is already unlocked.",
            ErrorType.Validation);

    // =========================================================
    // CONFLICT
    // =========================================================

    public static readonly Error EmailAlreadyExists =
        new(
            "User.Email.AlreadyExists",
            "Email already exists.",
            ErrorType.Conflict);

    public static readonly Error UsernameAlreadyExists =
        new(
            "User.Username.AlreadyExists",
            "Username already exists.",
            ErrorType.Conflict);

    // =========================================================
    // EMAIL
    // =========================================================

    public static readonly Error EmailNotConfirmed =
        new(
            "User.Email.NotConfirmed",
            "Email has not been confirmed.",
            ErrorType.Validation);

    // =========================================================
    // ROLE
    // =========================================================

    public static readonly Error RoleAlreadyAssigned =
        new(
            "User.Role.AlreadyAssigned",
            "Role has already been assigned.",
            ErrorType.Validation);

    public static readonly Error RoleNotAssigned =
        new(
            "User.Role.NotAssigned",
            "Role is not assigned to this user.",
            ErrorType.Validation);
}