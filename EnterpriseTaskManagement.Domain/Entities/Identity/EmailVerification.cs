using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Events.User;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents an email verification token created when a user registers.
/// This entity is only responsible for verifying the user's email address.
/// </summary>
public sealed class EmailVerification : AuditableEntity
{
    public const int DefaultExpiryMinutes = 5;

    private EmailVerification()
    {
    }

    private EmailVerification(
        Guid userId,
        string email,
        string code,
        DateTime expiresAt)
    {
        UserId = userId;
        Email = email.Trim();
        Code = code.Trim();
        ExpiresAt = expiresAt;
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = default!;
    public string Code { get; private set; } = default!;
    public string Email { get; private set; } = default!;

    /// <summary>
    /// Token used to verify the user's email.
    /// </summary>


    public DateTime ExpiresAt { get; private set; }

    public bool IsVerified { get; private set; }

    public DateTime? VerifiedAt { get; private set; }

    public bool IsExpired =>
        DateTime.UtcNow >= ExpiresAt;

    public static Result<EmailVerification> Create(
        Guid userId,
        string email,
        string username,
        string code,
        DateTime expiresAt)
    {
        if (userId == Guid.Empty)
        {
            return Result.Failure<EmailVerification>(
                CommonErrors.Validation);
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return Result.Failure<EmailVerification>(
                CommonErrors.Validation);
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            return Result.Failure<EmailVerification>(
                CommonErrors.Validation);
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return Result.Failure<EmailVerification>(
                CommonErrors.Validation);
        }

        if (expiresAt <= DateTime.UtcNow)
        {
            return Result.Failure<EmailVerification>(
                CommonErrors.Validation);
        }
        var emailVerification = new EmailVerification(
            userId,
            email,
            code,
            expiresAt);
        emailVerification.AddDomainEvent(
            new EmailVertificationCreateDomainEvent(
                userId,
                email,
                username,
                code));
        return Result.Success(emailVerification);
    }

    /// <summary>
    /// Verifies the email verification token.
    /// </summary>
        public Result Verify()
    {
        if (IsVerified)
        {
            return Result.Failure(
                UserErrors.EmailAlreadyVerified);
        }

        if (IsExpired)
        {
            return Result.Failure(
                UserErrors.EmailVerificationExpired);
        }

        IsVerified = true;
        VerifiedAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Vô hiệu hóa liên kết xác thực cũ khi người dùng yêu cầu gửi lại liên kết mới.
    /// </summary>
    public void ExpireNow()
    {
        if (IsVerified)
            return;

        var now = DateTime.UtcNow;
        if (ExpiresAt > now)
        {
            ExpiresAt = now.AddSeconds(-1);
        }
    }
    
}