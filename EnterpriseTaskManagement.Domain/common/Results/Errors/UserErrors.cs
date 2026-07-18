using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class UserErrors
{
    public static readonly Error NotFound =
        new(
            "User.NotFound",
            "User was not found.");

    public static readonly Error UsernameRequired =
        new(
            "User.Username.Required",
            "Username is required.");

    public static readonly Error EmailRequired =
        new(
            "User.Email.Required",
            "Email is required.");

    public static readonly Error PasswordRequired =
        new(
            "User.Password.Required",
            "Password is required.");

    public static readonly Error InvalidEmail =
        new(
            "User.Email.Invalid",
            "Email is invalid.");

    public static readonly Error EmailAlreadyExists =
        new(
            "User.Email.AlreadyExists",
            "Email already exists.");

    public static readonly Error UsernameAlreadyExists =
        new(
            "User.Username.AlreadyExists",
            "Username already exists.");

    public static readonly Error AlreadyLocked =
        new(
            "User.AlreadyLocked",
            "User account is already locked.");

    public static readonly Error AlreadyUnlocked =
        new(
            "User.AlreadyUnlocked",
            "User account is already unlocked.");

    public static readonly Error UserInactive =
        new(
            "User.Inactive",
            "User account is inactive.");

    public static readonly Error EmailNotConfirmed =
        new(
            "User.Email.NotConfirmed",
            "Email has not been confirmed.");

    public static readonly Error RoleAlreadyAssigned =
        new(
            "User.Role.AlreadyAssigned",
            "Role has already been assigned.");

    public static readonly Error RoleNotAssigned =
        new(
            "User.Role.NotAssigned",
            "Role is not assigned to this user.");
}