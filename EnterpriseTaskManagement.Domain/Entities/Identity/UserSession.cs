using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

public sealed class UserSession : AuditableEntity
{
    private UserSession()
    {
    }

    private UserSession(
        Guid userId,
        string sessionToken,
        string ipAddress,
        string userAgent,
        DateTime expiredAt)
    {
        UserId = userId;
        SessionToken = sessionToken.Trim();
        IpAddress = ipAddress.Trim();
        UserAgent = userAgent.Trim();
        LastActivityAt = DateTime.UtcNow;
        ExpiredAt = expiredAt;
        IsRevoked = false;
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = default!;

    /// <summary>
    /// Random session id trả về client (không dùng Id của DB).
    /// </summary>
    public string SessionToken { get; private set; } = default!;

    public string IpAddress { get; private set; } = default!;


    public string UserAgent { get; private set; } = default!;


    public DateTime LastActivityAt { get; private set; }

    public DateTime ExpiredAt { get; private set; }

    public bool IsRevoked { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public string? RevokedReason { get; private set; }

    public bool IsExpired =>
        DateTime.UtcNow >= ExpiredAt;

    public bool IsActive =>
        !IsRevoked &&
        !IsExpired;

    // Navigation
    public ICollection<RefreshToken> RefreshTokens { get; private set; }
        = new List<RefreshToken>();

    public static Result<UserSession> Create(
        Guid userId,
        string sessionToken,
        string ipAddress,
        string userAgent,
        DateTime expiredAt)
    {
        if (userId == Guid.Empty)
            return Result.Failure<UserSession>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(sessionToken))
            return Result.Failure<UserSession>(
                CommonErrors.Validation);

        if (expiredAt <= DateTime.UtcNow)
            return Result.Failure<UserSession>(
                CommonErrors.Validation);

        var session = new UserSession(
            userId,
            sessionToken,
            ipAddress,
            userAgent,
            expiredAt);

        return Result.Success(session);
    }

    /// <summary>
    /// Người dùng vẫn đang hoạt động.
    /// </summary>
    public void UpdateActivity()
    {
        LastActivityAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Logout hoặc Admin revoke.
    /// </summary>
    public Result Revoke(string reason)
    {
        if (IsRevoked)
            return Result.Success();

        IsRevoked = true;

        RevokedAt = DateTime.UtcNow;

        RevokedReason = reason;

        return Result.Success();
    }

    /// <summary>
    /// Kết thúc session ngay lập tức.
    /// </summary>
    public Result End(string reason)
    {
        var result = Revoke(reason);

        if (result.IsFailure)
            return result;

        ExpiredAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Gia hạn session.
    /// </summary>
    public Result Extend(DateTime newExpiredAt)
    {
        if (IsRevoked)
            return Result.Failure(CommonErrors.Validation);

        if (newExpiredAt <= DateTime.UtcNow)
            return Result.Failure(CommonErrors.Validation);

        ExpiredAt = newExpiredAt;

        return Result.Success();
    }
    
}