namespace EnterpriseTaskManagement.Application.Abstractions.Notifications;

public sealed record PushSubscriptionDto(
    Guid UserId,
    string Endpoint,
    string? P256Dh,
    string? Auth,
    DateTime CreatedAt);

public sealed record WebPushPayload(
    string Title,
    string Body,
    string Url,
    string Tag,
    Guid NotificationId);

public enum WebPushSendOutcome
{
    Delivered,
    GoneOrNotFound,
    TransientFailure
}

/// <summary>
/// Abstraction tầng truyền tải Web Push để tách biệt thư viện WebPush khỏi nghiệp vụ và dễ dàng viết unit test.
/// </summary>
public interface IWebPushTransport
{
    Task<WebPushSendOutcome> SendAsync(
        string endpoint,
        string p256dh,
        string auth,
        string payloadJson,
        string subject,
        string publicKey,
        string privateKey,
        CancellationToken cancellationToken = default);
}

public interface IWebPushService
{
    Task SaveSubscriptionAsync(
        Guid userId,
        string endpoint,
        string? p256dh,
        string? auth,
        string? userAgent = null,
        CancellationToken cancellationToken = default);

    Task<int> UnsubscribeAsync(
        Guid userId,
        string? endpoint = null,
        bool preserveSetting = false,
        CancellationToken cancellationToken = default);

    Task<int> CountActiveSubscriptionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    bool ShouldSendPush(string? notificationCode);

    Task<bool> SendPushAsync(
        Guid userId,
        string title,
        string message,
        string? url = null,
        CancellationToken cancellationToken = default);

    Task<bool> SendPushPayloadAsync(
        Guid userId,
        WebPushPayload payload,
        CancellationToken cancellationToken = default);

    string GetVapidPublicKey();

    bool IsConfigured();
}
