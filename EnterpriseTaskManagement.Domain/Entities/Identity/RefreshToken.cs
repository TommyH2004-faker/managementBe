using EnterpriseTaskManagement.Domain.Common;

using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents a refresh token used to renew JWT access tokens.
/// </summary>
public sealed class RefreshToken : AuditableEntity
{
    private RefreshToken()
    {
    }

    private RefreshToken(
        Guid userId,
        Guid userSessionId,
        string tokenHash,
        DateTime expiresAt,
        string createdByIp)
    {
        UserId = userId;
        UserSessionId = userSessionId;
        TokenHash = tokenHash;

        ExpiresAt = expiresAt;

        CreatedByIp = createdByIp;

        IsRevoked = false;
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = default!;

    public  string TokenHash { get; private set; } = default!;
    public DateTime ExpiresAt { get; private set; }

    public bool IsRevoked { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public string? RevokedByIp { get; private set; }

    public string? ReplacedByTokenHash { get; private set; } 

    public string CreatedByIp { get; private set; } = default!;

    public string? ReasonRevoked { get; private set; }

    public bool IsExpired
        => DateTime.UtcNow >= ExpiresAt;

    public bool IsActive
        => !IsRevoked && !IsExpired;
    public Guid UserSessionId { get; private set; }

    public UserSession UserSession { get; private set; } = default!;
    public static Result<RefreshToken> Create(
        Guid userId,
        Guid userSessionId,
        string tokenHash,
        DateTime expiresAt,
        string createdByIp)
    {
        if (userSessionId == Guid.Empty)
            return Result.Failure<RefreshToken>(
                CommonErrors.Validation);
        if (userId == Guid.Empty)
            return Result.Failure<RefreshToken>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(tokenHash))
            return Result.Failure<RefreshToken>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(createdByIp))
            return Result.Failure<RefreshToken>(
                CommonErrors.Validation);
        if (expiresAt <= DateTime.UtcNow)
        return Result.Failure<RefreshToken>(
            CommonErrors.Validation);
        var refreshToken = new RefreshToken(
            userId,
            userSessionId,
            tokenHash.Trim(),
            expiresAt,
            createdByIp.Trim());
        return Result.Success(refreshToken);
    }

    public Result Revoke(
        string revokedByIp,
        string reason,
        string? replacedByTokenHash = null)
    {
        if (IsRevoked)
            return Result.Success();

        if (string.IsNullOrWhiteSpace(revokedByIp))
            return Result.Failure(CommonErrors.Validation);

        IsRevoked = true;

        RevokedAt = DateTime.UtcNow;

        RevokedByIp = revokedByIp.Trim();

        ReasonRevoked = reason;

        ReplacedByTokenHash = replacedByTokenHash;

        return Result.Success();
    }

    public Result Extend(DateTime newExpiredAt)
    {
        if (IsRevoked)
            return Result.Failure(CommonErrors.Validation);

        if (newExpiredAt <= DateTime.UtcNow)
            return Result.Failure(CommonErrors.Validation);

        ExpiresAt = newExpiredAt;

        return Result.Success();
    }
}