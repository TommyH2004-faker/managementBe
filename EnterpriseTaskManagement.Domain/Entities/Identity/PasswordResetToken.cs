using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents a password reset token.
/// </summary>
public sealed class PasswordResetToken : AuditableEntity
{
    private PasswordResetToken()
    {
    }

    private PasswordResetToken(
        Guid userId,
        string token,
        DateTime expiresAt)
    {
        UserId = userId;
        Token = token.Trim();
        ExpiresAt = expiresAt;
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = default!;

    public string Token { get; private set; } = default!;

    public DateTime ExpiresAt { get; private set; }

    public bool IsUsed { get; private set; }

    public DateTime? UsedAt { get; private set; }

    public bool IsExpired =>
        DateTime.UtcNow >= ExpiresAt;

    public bool IsAvailable =>
        !IsUsed && !IsExpired;

    public static Result<PasswordResetToken> Create(
        Guid userId,
        string token,
        DateTime expiresAt)
    {
        if (userId == Guid.Empty)
            return Result.Failure<PasswordResetToken>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(token))
            return Result.Failure<PasswordResetToken>(
                CommonErrors.Validation);

        if (expiresAt <= DateTime.UtcNow)
            return Result.Failure<PasswordResetToken>(
                CommonErrors.Validation);

        return Result.Success(
            new PasswordResetToken(
                userId,
                token,
                expiresAt));
    }

    public Result Use()
    {
        if (IsUsed)
            return Result.Failure(
                CommonErrors.Validation);

        if (IsExpired)
            return Result.Failure(
                CommonErrors.Validation);

        IsUsed = true;
        UsedAt = DateTime.UtcNow;

        return Result.Success();
    }
}