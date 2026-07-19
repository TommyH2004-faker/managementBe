using EnterpriseTaskManagement.Domain.Common;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

public sealed class UserSession : AuditableEntity
{
    private UserSession()
    {
    }

    private UserSession(
        Guid userId,
        string sessionId,
        string ipAddress,
        string device,
        string browser,
        string operatingSystem,
        DateTime expiredAt)
    {
        UserId = userId;
        SessionId = sessionId;

        IpAddress = ipAddress.Trim();

        Device = device.Trim();

        Browser = browser.Trim();

        OperatingSystem = operatingSystem.Trim();

        StartedAt = DateTime.UtcNow;

        ExpiredAt = expiredAt;

        IsRevoked = false;
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = default!;

    public string SessionId { get; private set; } = default!;

    public string IpAddress { get; private set; } = default!;

    public string Device { get; private set; } = default!;

    public string Browser { get; private set; } = default!;

    public string OperatingSystem { get; private set; } = default!;

    public DateTime StartedAt { get; private set; }

    public DateTime ExpiredAt { get; private set; }

    public bool IsRevoked { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public bool IsActive =>
        !IsRevoked &&
        ExpiredAt > DateTime.UtcNow;

    public static UserSession Create(
        Guid userId,
        string sessionId,
        string ipAddress,
        string device,
        string browser,
        string operatingSystem,
        DateTime expiredAt)
    {
        return new UserSession(
            userId,
            sessionId,
            ipAddress,
            device,
            browser,
            operatingSystem,
            expiredAt);
    }

    public void Revoke()
    {
        if (IsRevoked)
            return;

        IsRevoked = true;
        RevokedAt = DateTime.UtcNow;
    }
}