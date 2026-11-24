using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Notification;

/// <summary>
/// Lưu trữ thông tin đăng ký Web Push (VAPID) theo từng thiết bị/trình duyệt của người dùng.
/// Một người dùng có thể có nhiều thiết bị; Endpoint là duy nhất toàn hệ thống.
/// </summary>
public sealed class PushSubscription : BaseEntity
{
    private PushSubscription()
    {
    }

    private PushSubscription(
        Guid userId,
        string endpoint,
        string p256dh,
        string auth,
        string? userAgent)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Endpoint = endpoint.Trim();
        P256dh = p256dh.Trim();
        Auth = auth.Trim();
        UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : userAgent.Trim();
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        LastUsedAt = null;
        FailureCount = 0;
    }

    public Guid UserId { get; private set; }
    public string Endpoint { get; private set; } = default!;
    public string P256dh { get; private set; } = default!;
    public string Auth { get; private set; } = default!;
    public string? UserAgent { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastUsedAt { get; private set; }
    public int FailureCount { get; private set; }

    public static Result<PushSubscription> Create(
        Guid userId,
        string endpoint,
        string p256dh,
        string auth,
        string? userAgent = null)
    {
        if (userId == Guid.Empty ||
            string.IsNullOrWhiteSpace(endpoint) ||
            string.IsNullOrWhiteSpace(p256dh) ||
            string.IsNullOrWhiteSpace(auth))
        {
            return Result.Failure<PushSubscription>(CommonErrors.Validation);
        }

        return Result.Success(new PushSubscription(userId, endpoint, p256dh, auth, userAgent));
    }

    public void RefreshSubscription(Guid userId, string p256dh, string auth, string? userAgent)
    {
        UserId = userId;
        P256dh = p256dh.Trim();
        Auth = auth.Trim();
        UserAgent = string.IsNullOrWhiteSpace(userAgent) ? UserAgent : userAgent.Trim();
        IsActive = true;
        FailureCount = 0;
    }

    public void MarkDelivered(DateTime? utcNow = null)
    {
        LastUsedAt = utcNow ?? DateTime.UtcNow;
        FailureCount = 0;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void RecordTransientFailure(int maxFailureCount)
    {
        FailureCount++;
        if (FailureCount >= Math.Max(1, maxFailureCount))
        {
            IsActive = false;
        }
    }
}
