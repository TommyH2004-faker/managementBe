
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;

using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Events.User;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents a system user.
/// Aggregate Root.
/// </summary>
public sealed class User : AggregateRoot
{
    private readonly List<UserRole> _userRoles = new();
    private readonly List<RefreshToken> _refreshTokens = new();
    private readonly List<LoginHistory> _loginHistories = new();
    private readonly List<PasswordResetToken> _passwordResetTokens = new();
    private readonly List<EmailInvitation> _emailInvitations = new();

    private User()
    {
    }

    private User(
        Username username,
        Email email,
        PasswordCredential passwordHash,
        string firstName,
        string lastName,
        Gender gender)
    {
        Email = email;
        PasswordHash = passwordHash;
        Username = username;
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Gender = gender;
        Status = UserStatus.PendingActivation;
        EmailConfirmed = false;
        FailedLoginCount = 0;
        MustChangePassword = false;
    }

    #region Identity

    public Email Email { get; private set; } = default!;

    public PasswordCredential PasswordHash { get; private set; } = default!;

    #endregion

    #region Personal
    public Username Username { get; private set; } = default!;
    public string FirstName { get; private set; } = default!;

    public string LastName { get; private set; } = default!;

    public string FullName
        => $"{FirstName} {LastName}";

    public Gender Gender { get; private set; }

    public DateTime? DateOfBirth { get; private set; }

    public string? AvatarUrl { get; private set; }

    public string? PhoneNumber { get; private set; }

    #endregion

    #region Account

    public UserStatus Status { get; private set; }

    public bool EmailConfirmed { get; private set; }

    public bool MustChangePassword { get; private set; }


    public DateTime? LockoutEnd { get; private set; }

    public int FailedLoginCount { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public DateTime? LastPasswordChangedAt { get; private set; }

    #endregion

    #region Navigations

    public IReadOnlyCollection<UserRole> UserRoles
        => _userRoles.AsReadOnly();

    public IReadOnlyCollection<RefreshToken> RefreshTokens
        => _refreshTokens.AsReadOnly();

    public IReadOnlyCollection<LoginHistory> LoginHistories
        => _loginHistories.AsReadOnly();

    public IReadOnlyCollection<PasswordResetToken> PasswordResetTokens
        => _passwordResetTokens.AsReadOnly();

    public IReadOnlyCollection<EmailInvitation> EmailInvitations
        => _emailInvitations.AsReadOnly();

    #endregion
    public static Result<User> Register(
        Username? username,
        Email email,
        PasswordCredential password,
        string firstName,
        string lastName,
        Gender gender)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            return Result.Failure<User>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(lastName))
            return Result.Failure<User>(CommonErrors.Validation);

        var user = new User(
            username,
            email,
            password,
            firstName,
            lastName,
            gender);

        user.Raise(
            new UserRegisterDomainEvent(
                user.Id,
                user.Email.Value,
                user.FullName));

        return Result.Success(user);
    }
}