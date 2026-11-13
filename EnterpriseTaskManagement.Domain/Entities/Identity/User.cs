
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Events.Employee;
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
    public UserStatus Status { get; set; } 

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

    /// Last realtime activity / disconnect time (persisted across server restarts)
    public DateTime? LastSeenAt { get; set; }

    /// IP of last login
    public string? LastLoginIp { get; set; }


    /// Navigation: User sessions
    public ICollection<UserSession> UserSessions { get; set; } = new List<UserSession>();
    #endregion

    #region Account
    public EmployeeProfile? EmployeeProfile { get; private set; }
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

        return Result.Success(user);
    }

    public void ActivateAsAdminCreatedAccount()
    {
        Status = UserStatus.Active;
        IsEmailVerified = true;
        EmailVerifiedAt = DateTime.UtcNow;
    }

    public void RaiseRegistered()
    {
        AddDomainEvent(
            new UserRegisterDomainEvent(
                Id,
                Email.Value,
                Username.Value));
    }

    public void RaiseEmployeeCreated(
        Guid employeeId,
        string employeeCode,
        string fullName,
        string temporaryPassword,
        string departmentName,
        string positionName)
    {
        AddDomainEvent(
            new EmployeeCreatedDomainEvent(
                Id,
                employeeId,
                employeeCode,
                fullName,
                Email.Value,
                Username.Value,
                temporaryPassword,
                departmentName,
                positionName));
    }
   /// <summary>
    /// Gán Role cho User tuân thủ encapsulation của Aggregate Root.
    /// </summary>
    public Result AssignRole(Guid roleId)
    {
        if (_userRoles.Any(ur => ur.RoleId == roleId))
        {
            return Result.Failure(
                new Error(
                    "User.RoleAlreadyAssigned",
                    "User already has this role."));
        }

        var userRole = UserRole.Create(
            Id,
            roleId);

        _userRoles.Add(userRole);

        return Result.Success();
    }
        public void ClearRoles()
    {
        _userRoles.Clear();
    }
    public Result UpdateContactDetails(Email email, string fullName)
    {
        if (email is null || string.IsNullOrWhiteSpace(fullName))
            return Result.Failure(CommonErrors.Validation);

        var nameParts = fullName
            .Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        Email = email;
        FirstName = nameParts[0];
        LastName = nameParts.Length == 1
            ? nameParts[0]
            : string.Join(' ', nameParts.Skip(1));

        return Result.Success();
    }
    public Result Update(
        string username,
        string email,
        string fullName,
        UserStatus status)
    {
        if (string.IsNullOrWhiteSpace(username))
            return Result.Failure(UserErrors.UsernameRequired);

        if (string.IsNullOrWhiteSpace(email))
            return Result.Failure(UserErrors.EmailRequired);

        if (string.IsNullOrWhiteSpace(fullName))
            return Result.Failure(CommonErrors.Validation);

        var usernameResult = Username.Create(username);

        if (usernameResult.IsFailure)
            return Result.Failure(usernameResult.Error);

        var emailResult = Email.Create(email);

        if (emailResult.IsFailure)
            return Result.Failure(emailResult.Error);

        var nameParts = fullName
            .Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (nameParts.Length == 0)
            return Result.Failure(CommonErrors.Validation);

        Username = usernameResult.Value;
        Email = emailResult.Value;

        FirstName = nameParts[0];

        LastName = nameParts.Length == 1
            ? string.Empty
            : string.Join(' ', nameParts.Skip(1));

        Status = status;

        return Result.Success();
    }
    /// Xử lý khi Đăng nhập thành công
    /// </summary>
        public Result RecordSuccessfulLogin()
    {
        if (IsLockedOut())
        {
            return Result.Failure(
                UserErrors.AccountLocked);
        }

        FailedLoginCount = 0;
        LockoutEnd = null;
        LastLoginAt = DateTime.UtcNow;
        LastSeenAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Xử lý khi Đăng nhập thất bại (Cập nhật số lần thử & tự động khóa nếu quá giới hạn)
    /// </summary>
        public void RecordFailedLogin(
        int maxFailedAttempts = 5,
        int lockoutMinutes = 1)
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
        if (LockoutEnd is null)
        {
            return false;
        }

        if (DateTime.UtcNow >= LockoutEnd)
        {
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
    if (IsDeleted)
    {
        return Result.Failure(
            UserErrors.UserDeleted);
    }

    if (IsLockedOut())
    {
        return Result.Failure(
            UserErrors.AccountLocked);
    }

    if (Status != UserStatus.Active)
    {
        return Result.Failure(
            UserErrors.UserInactive);
    }

    return Result.Success();
}
    /// Thay đổi mật khẩu của User.
    /// </summary>
        public Result ChangePassword(
        PasswordCredential passwordCredential)
    {
        if (passwordCredential is null)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        if (IsDeleted)
        {
            return Result.Failure(
                UserErrors.UserDeleted);
        }

       
        PasswordHash = passwordCredential;

        LastPasswordChangedAt = passwordCredential.ChangedAt;

        return Result.Success();
    }

    /// <summary>
    /// Tự động nâng cấp độ mạnh thuật toán băm khi đăng nhập mà vẫn giữ nguyên trạng thái MustChangePassword.
    /// </summary>
    public void UpgradePasswordHash(string upgradedHash, string algorithm = "PBKDF2-SHA256")
    {
        PasswordHash = PasswordHash.UpgradeHash(upgradedHash, algorithm);
    }
    /// <summary>
    /// Hệ thống đặt mật khẩu tạm thời khi người dùng quên mật khẩu.
    /// </summary>
    public Result ForgotPassword(
        PasswordCredential temporaryPasswordCredential,
        string temporaryPassword)
    {
        if (temporaryPasswordCredential is null)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        if (string.IsNullOrWhiteSpace(temporaryPassword))
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        if (IsDeleted)
        {
            return Result.Failure(
                UserErrors.UserDeleted);
        }

        PasswordHash = temporaryPasswordCredential;

        LastPasswordChangedAt = DateTime.UtcNow;

        AddDomainEvent(
            new ForgotPasswordUserDomainEvent(
                Id,
                Email.Value,
                temporaryPassword));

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
    public Result VerifyEmail()
    {
        if (IsDeleted)
        {
            return Result.Failure(
                UserErrors.UserDeleted);
        }

        if (IsEmailVerified)
        {
            return Result.Failure(
                UserErrors.EmailAlreadyVerified);
        }

        IsEmailVerified = true;
        EmailVerifiedAt = DateTime.UtcNow;
        Status = UserStatus.Active;

        return Result.Success();
    }
        public Result RemoveRole(Guid roleId)
    {
        var userRole = _userRoles
            .FirstOrDefault(x => x.RoleId == roleId);

        if (userRole is null)
            return Result.Failure(
                UserErrors.RoleNotAssigned);

        _userRoles.Remove(userRole);

        return Result.Success();
    }
        public Result ChangeAvatar(string? avatarUrl)
    {
        AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl)
            ? null
            : avatarUrl.Trim();

        return Result.Success();
    }

    public Result UpdatePersonalDetails(
        string firstName,
        string lastName,
        Gender gender,
        DateTime? dateOfBirth,
        string? phoneNumber)
    {
        firstName = firstName?.Trim() ?? string.Empty;
        lastName = lastName?.Trim() ?? string.Empty;
        phoneNumber = string.IsNullOrWhiteSpace(phoneNumber)
            ? null
            : phoneNumber.Trim();

        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName))
        {
            return Result.Failure(CommonErrors.Validation);
        }

        if (dateOfBirth.HasValue &&
            dateOfBirth.Value.Date > DateTime.UtcNow.Date)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        FirstName = firstName;
        LastName = lastName;
        Gender = gender;
        DateOfBirth = dateOfBirth;
        PhoneNumber = phoneNumber;

        return Result.Success();
    }
    public Result UpdateAvatar(string avatarUrl)
{
    if (string.IsNullOrWhiteSpace(avatarUrl))
    {
        return Result.Failure(CommonErrors.Validation);
    }
 
    AvatarUrl = avatarUrl;
    // UpdatedAt = DateTime.UtcNow; // nếu entity của bạn có
 
    return Result.Success();
}

}