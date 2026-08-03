using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class UserErrors
{
    public static readonly Error NotFound =
        new(
            "User.NotFound",
            "User was not found.", ErrorType.NotFound);

    public static readonly Error UsernameRequired =
        new(
            "User.Username.Required",
            "Username is required.", ErrorType.Validation);

    public static readonly Error EmailRequired =
        new(
            "User.Email.Required",
            "Email is required.", ErrorType.Validation);

    public static readonly Error PasswordRequired =
        new(
            "User.Password.Required",
            "Password is required.", ErrorType.Validation);

    public static readonly Error InvalidEmail =
        new(
            "User.Email.Invalid",
            "Email is invalid.", ErrorType.Validation);

    public static readonly Error EmailAlreadyExists =
        new(
            "User.Email.AlreadyExists",
            "Email already exists.", ErrorType.Conflict );

    public static readonly Error UsernameAlreadyExists =
        new(
            "User.Username.AlreadyExists",
            "Username already exists.", ErrorType.Conflict);

    public static readonly Error AlreadyLocked =
        new(
            "User.AlreadyLocked",
            "User account is already locked.", ErrorType.Validation);

    public static readonly Error AlreadyUnlocked =
        new(
            "User.AlreadyUnlocked",
            "User account is already unlocked.", ErrorType.Validation);

    public static readonly Error UserInactive =
        new(
            "User.Inactive",
            "User account is inactive.", ErrorType.Validation);

    public static readonly Error EmailNotConfirmed =
        new(
            "User.Email.NotConfirmed",
            "Email has not been confirmed.", ErrorType.Validation);

    public static readonly Error RoleAlreadyAssigned =
        new(
            "User.Role.AlreadyAssigned",
            "Role has already been assigned.", ErrorType.Validation);

    public static readonly Error RoleNotAssigned =
        new(
            "User.Role.NotAssigned",
            "Role is not assigned to this user.", ErrorType.Validation);
}