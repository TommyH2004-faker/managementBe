
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Events.User;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents a system user.
/// Aggregate Root.
/// </summary>
public sealed class User : AggregateRoot
{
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
        FailedLoginCount = 0;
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


    /// Status of the user account
    public UserStatus Status { get; set; } = UserStatus.Active;

    /// Is email verified
    public bool IsEmailVerified { get; set; } = false;

    /// When was email verified
    public DateTime? EmailVerifiedAt { get; set; }

    /// Number of failed login attempts
    public int FailedLoginCount { get; set; } = 0;

    /// user có đang bị khóa tạm thời hay không (ví dụ: khóa 1 phút sau 5 lần đăng nhập thất bại)
    public bool IsTemporarilyLocked { get; set; } = false;

    /// When lock expires
    public DateTime? LockedUntil { get; set; }

    /// Last login time
    public DateTime? LastLoginAt { get; set; }

    /// IP of last login
    public string? LastLoginIp { get; set; }


    /// Navigation: User sessions
    public ICollection<UserSession> UserSessions { get; set; } = new List<UserSession>();
    #endregion

    #region Account

    public DateTime? LockoutEnd { get; private set; }
    public DateTime? LastPasswordChangedAt { get; private set; }

    #endregion

    #region Navigations
    private readonly List<UserRole> _userRoles = new();

    public IReadOnlyCollection<UserRole> UserRoles
        => _userRoles.AsReadOnly();
        public ICollection<EmailVerification> EmailVerifications
    {
        get;
        private set;
    } = new List<EmailVerification>();

    public ICollection<ProjectInvitation> SentProjectInvitations
    {
        get;
        private set;
    } = new List<ProjectInvitation>();
    #endregion

  
    public static Result<User> Register(
        Username username,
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
   /// <summary>
    /// Gán Role cho User tuân thủ encapsulation của Aggregate Root.
    /// </summary>
    public Result AssignRole(Guid roleId, bool isPrimary = false, Guid? assignedBy = null, DateTime? expiredAt = null)
    {
        if (_userRoles.Any(ur => ur.RoleId == roleId ))
        {
            return Result.Failure(new Error("User.RoleAlreadyAssigned", "User already has this active role."));
        }

        var userRole = UserRole.Create(Id, roleId, isPrimary, assignedBy);
        _userRoles.Add(userRole);

        return Result.Success();
    }
    /// Xử lý khi Đăng nhập thành công
    /// </summary>
    public Result RecordSuccessfulLogin()
    {
        if (IsLockedOut())
        {
            return Result.Failure(new Error("Auth.Locked", "Tài khoản đang bị khóa."));
        }

        FailedLoginCount = 0;
        LockoutEnd = null;
        LastLoginAt = DateTime.UtcNow;
        Status = UserStatus.Active;

        return Result.Success();
    }

    /// <summary>
    /// Xử lý khi Đăng nhập thất bại (Cập nhật số lần thử & tự động khóa nếu quá giới hạn)
    /// </summary>
    public void RecordFailedLogin(int maxFailedAttempts = 5, int lockoutMinutes = 1)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= maxFailedAttempts)
        {
            LockoutEnd = DateTime.UtcNow.AddMinutes(lockoutMinutes);
            Status = UserStatus.Locked;
        }
    }
    /// <summary>
    /// Kiểm tra tài khoản có đang bị khóa hay không
    /// </summary>
    public bool IsLockedOut()
    {
        if (Status != UserStatus.Locked)
            return false;

        if (LockoutEnd == null || DateTime.UtcNow >= LockoutEnd)
        {
            Status = UserStatus.Active;
            LockoutEnd = null;
            FailedLoginCount = 0;

            return false;
        }

        return true;
    }

    /// <summary>
    /// Kiểm tra các điều kiện để có thể đăng nhập
    /// </summary>
    public Result CanLogin()
    {
        if (Status != UserStatus.Active)
            return Result.Failure(UserErrors.UserInactive);

        if (IsDeleted)
            return Result.Failure(UserErrors.UserDeleted);

        if (!IsEmailVerified)
            return Result.Failure(UserErrors.EmailUnverified);

        if (IsLockedOut())
            return Result.Failure(UserErrors.AccountLocked);

        return Result.Success();
    }

    /// <summary>
    /// Xác nhận email và kích hoạt tài khoản
    /// </summary>
    public Result ConfirmEmail()
    {
        if (IsEmailVerified)
        {
            return Result.Failure(new Error("User.EmailAlreadyVerified", "Email has already been verified."));
        }

        IsEmailVerified = true;
        EmailVerifiedAt = DateTime.UtcNow;
        Status = UserStatus.Active;

        return Result.Success();
    }

    /// <summary>
    /// Thay đổi mật khẩu của User
    /// </summary>
    public Result ChangePassword(PasswordCredential passwordCredential)
    {
        if (passwordCredential == null)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        PasswordHash = passwordCredential;
        LastPasswordChangedAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Thêm Session mới và xử lý giới hạn số lượng Session đồng thời
    /// </summary>
    public void AddSession(UserSession session, int maxSessionsPerUser)
    {
        if (UserSessions == null)
            return;

        if (UserSessions.Count >= maxSessionsPerUser)
        {
            var oldestSession = UserSessions
                .OrderBy(s => s.CreatedAt)
                .FirstOrDefault();
            
            if (oldestSession != null)
            {
                UserSessions.Remove(oldestSession);
            }
        }

        UserSessions.Add(session);
    }
    
}