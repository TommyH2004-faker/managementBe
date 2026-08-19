using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents an email verification token created when a user registers.
/// This entity is only responsible for verifying the user's email address.
/// </summary>
public sealed class EmailVerification : AuditableEntity
{
    private EmailVerification()
    {
    }

    private EmailVerification(
        Guid userId,
        string email,
        string token,
        DateTime expiresAt)
    {
        UserId = userId;
        Email = email.Trim();
        Token = token.Trim();
        ExpiresAt = expiresAt;
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = default!;

    public string Email { get; private set; } = default!;

    /// <summary>
    /// Token used to verify the user's email.
    /// </summary>
    public string Token { get; private set; } = default!;

    public DateTime ExpiresAt { get; private set; }

    public bool IsVerified { get; private set; }

    public DateTime? VerifiedAt { get; private set; }

    public bool IsExpired =>
        DateTime.UtcNow >= ExpiresAt;

    public static Result<EmailVerification> Create(
        Guid userId,
        string email,
        string token,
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

        if (string.IsNullOrWhiteSpace(token))
        {
            return Result.Failure<EmailVerification>(
                CommonErrors.Validation);
        }

        if (expiresAt <= DateTime.UtcNow)
        {
            return Result.Failure<EmailVerification>(
                CommonErrors.Validation);
        }

        return Result.Success(
            new EmailVerification(
                userId,
                email,
                token,
                expiresAt));
    }

    /// <summary>
    /// Verifies the email verification token.
    /// </summary>
    public Result Verify()
    {
        if (IsVerified)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        if (IsExpired)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        IsVerified = true;
        VerifiedAt = DateTime.UtcNow;

        return Result.Success();
    }
}