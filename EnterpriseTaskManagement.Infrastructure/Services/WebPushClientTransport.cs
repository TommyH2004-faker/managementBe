using System.Net;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using Microsoft.Extensions.Logging;
using WebPush;

namespace EnterpriseTaskManagement.Infrastructure.Services;

/// <summary>
/// Tầng truyền tải Web Push thật theo chuẩn RFC 8291/8292 (VAPID) sử dụng thư viện WebPush.
/// </summary>
public sealed class WebPushClientTransport : IWebPushTransport
{
    private readonly ILogger<WebPushClientTransport> _logger;

    public WebPushClientTransport(ILogger<WebPushClientTransport> logger)
    {
        _logger = logger;
    }

    public async Task<WebPushSendOutcome> SendAsync(
        string endpoint,
        string p256dh,
        string auth,
        string payloadJson,
        string subject,
        string publicKey,
        string privateKey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var client = new WebPushClient();
            var subscription = new PushSubscription(endpoint, p256dh, auth);
            var vapidDetails = new VapidDetails(subject, publicKey, privateKey);

            await client.SendNotificationAsync(subscription, payloadJson, vapidDetails);
            return WebPushSendOutcome.Delivered;
        }
        catch (WebPushException ex)
        {
            if (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
            {
                _logger.LogInformation(
                    "Push subscription hết hạn hoặc không còn tồn tại (HTTP {StatusCode}) cho endpoint {Endpoint}.",
                    (int)ex.StatusCode, endpoint);
                return WebPushSendOutcome.GoneOrNotFound;
            }

            _logger.LogWarning(
                ex,
                "Gửi Web Push gặp lỗi HTTP {StatusCode} cho endpoint {Endpoint}.",
                (int)ex.StatusCode, endpoint);
            return WebPushSendOutcome.TransientFailure;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gửi Web Push gặp lỗi ngoại lệ cho endpoint {Endpoint}.", endpoint);
            return WebPushSendOutcome.TransientFailure;
        }
    }
}
