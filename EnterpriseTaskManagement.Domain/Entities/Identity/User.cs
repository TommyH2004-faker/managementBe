using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity.Enums;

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
        Email email,
        string passwordHash,
        string firstName,
        string lastName,
        Gender gender)
    {
        Email = email;
        PasswordHash = passwordHash;

        FirstName = firstName.Trim();
        LastName = lastName.Trim();

        Gender = gender;

        Status = UserStatus.PendingActivation;

        EmailConfirmed = false;

        IsLocked = false;

        FailedLoginCount = 0;

        FirstLogin = true;
    }

    #region Identity

    public Email Email { get; private set; } = default!;

    public string PasswordHash { get; private set; } = default!;

    #endregion

    #region Personal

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

    public bool FirstLogin { get; private set; }

    public bool IsLocked { get; private set; }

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
}