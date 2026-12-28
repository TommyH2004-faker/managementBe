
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
        => string.IsNullOrWhiteSpace(LastName)
            ? FirstName
            : $"{FirstName} {LastName}";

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
    public Guid? RequestedDepartmentId { get; private set; }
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
        Gender gender,
        Guid? requestedDepartmentId = null)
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

        if (requestedDepartmentId.HasValue && requestedDepartmentId.Value != Guid.Empty)
        {
            user.RequestedDepartmentId = requestedDepartmentId.Value;
        }

        return Result.Success(user);
    }

    public void SetRequestedDepartment(Guid? departmentId)
    {
        RequestedDepartmentId = departmentId.HasValue && departmentId.Value != Guid.Empty
            ? departmentId.Value
            : null;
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
            ? string.Empty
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

    /// <summary>
    /// Xóa mềm tài khoản: chuyển trạng thái sang Deleted (giữ lại bản ghi để giữ vết Audit và cho phép Admin mở lại).
    /// </summary>
    public Result MarkAsDeleted()
    {
        Status = UserStatus.Deleted;
        return Result.Success();
    }
    /// <summary>
    /// Xử lý khi Đăng nhập thành công: kiểm tra điều kiện đăng nhập, xóa bộ đếm khóa tạm thời,
    /// không bao giờ tự ý ghi đè trạng thái quản trị tài khoản (Status).
    /// </summary>
    public Result RecordSuccessfulLogin()
    {
        var canLoginResult = CanLogin();
        if (canLoginResult.IsFailure)
        {
            return canLoginResult;
        }

        ResetFailedLogin();
        LastLoginAt = DateTime.UtcNow;
        LastSeenAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Đặt lại bộ đếm đăng nhập sai và trạng thái khóa tạm thời (không thay đổi Status quản trị).
    /// </summary>
    public void ResetFailedLogin()
    {
        FailedLoginCount = 0;
        LockoutEnd = null;
        LockedUntil = null;
        IsTemporarilyLocked = false;
    }

    /// <summary>
    /// Xử lý khi Đăng nhập thất bại: tăng số lần thử và chỉ bật khóa tạm thời (LockoutEnd),
    /// tuyệt đối không ghi đè trạng thái quản trị tài khoản (UserStatus).
    /// </summary>
    public void RecordFailedLogin(
        int maxFailedAttempts = 5,
        int lockoutMinutes = 1)
    {
        FailedLoginCount++;

        if (FailedLoginCount >= maxFailedAttempts)
        {
            var lockoutUntil = DateTime.UtcNow.AddMinutes(lockoutMinutes);
            LockoutEnd = lockoutUntil;
            LockedUntil = lockoutUntil;
            IsTemporarilyLocked = true;
        }
    }

    /// <summary>
    /// Kiểm tra tài khoản có đang trong thời gian khóa đăng nhập tạm thời hay không.
    /// Khi hết hạn khóa tạm thời, chỉ xóa các trường temporary lockout, không bao giờ đổi Status sang Active.
    /// </summary>
    public bool IsLockedOut()
    {
        var effectiveLockoutEnd = LockoutEnd ?? LockedUntil;

        if (effectiveLockoutEnd is null)
        {
            IsTemporarilyLocked = false;
            return false;
        }

        if (DateTime.UtcNow >= effectiveLockoutEnd.Value)
        {
            ResetFailedLogin();
            return false;
        }

        return true;
    }

    /// <summary>
    /// Kiểm tra các điều kiện để có thể đăng nhập (phân tách rõ trạng thái quản trị và khóa tạm thời).
    /// </summary>
    public Result CanLogin()
    {
        if (IsDeleted || Status == UserStatus.Deleted)
        {
            return Result.Failure(
                UserErrors.UserDeleted);
        }

        // Dọn trạng thái khóa tạm thời nếu đã hết hạn trước khi xét các điều kiện còn lại
        var isTemporarilyLockedOut = IsLockedOut();

        // Khóa quản trị do Admin thiết lập: luôn bị chặn dù khóa tạm thời đã hết hạn
        if (Status == UserStatus.Locked)
        {
            return Result.Failure(
                UserErrors.AccountLocked);
        }

        if (isTemporarilyLockedOut)
        {
            return Result.Failure(
                UserErrors.AccountLocked);
        }

        if (Status == UserStatus.PendingActivation)
        {
            return Result.Failure(
                UserErrors.EmailUnverified);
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
    /// Tạo sự kiện yêu cầu đặt lại mật khẩu qua liên kết email (không ghi đè mật khẩu hiện tại).
    /// </summary>
    public Result RequestPasswordReset(string resetToken)
    {
        if (string.IsNullOrWhiteSpace(resetToken))
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        if (IsDeleted)
        {
            return Result.Failure(
                UserErrors.UserDeleted);
        }

        AddDomainEvent(
            new ForgotPasswordUserDomainEvent(
                Id,
                Email.Value,
                resetToken));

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

        if (string.IsNullOrWhiteSpace(firstName))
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