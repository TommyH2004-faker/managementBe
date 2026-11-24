using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Notification;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.Infrastructure.Services;

public sealed class WebPushService : IWebPushService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ApplicationDbContext _db;
    private readonly IWebPushTransport _transport;
    private readonly WebPushOptions _options;
    private readonly ILogger<WebPushService> _logger;

    public WebPushService(
        ApplicationDbContext db,
        IWebPushTransport transport,
        IOptions<WebPushOptions> options,
        ILogger<WebPushService> logger)
    {
        _db = db;
        _transport = transport;
        _options = options.Value;
        _logger = logger;
    }

    public async Task SaveSubscriptionAsync(
        Guid userId,
        string endpoint,
        string? p256dh,
        string? auth,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty ||
            string.IsNullOrWhiteSpace(endpoint) ||
            string.IsNullOrWhiteSpace(p256dh) ||
            string.IsNullOrWhiteSpace(auth))
        {
            throw new ArgumentException("Thông tin đăng ký Web Push (endpoint, p256dh, auth) không hợp lệ.");
        }

        var normalizedEndpoint = endpoint.Trim();
        var existing = await _db.PushSubscriptions
            .FirstOrDefaultAsync(x => x.Endpoint == normalizedEndpoint, cancellationToken);

        if (existing is not null)
        {
            existing.RefreshSubscription(userId, p256dh, auth, userAgent);
        }
        else
        {
            var created = PushSubscription.Create(userId, normalizedEndpoint, p256dh, auth, userAgent);
            if (created.IsFailure)
                throw new ArgumentException(created.Error.Description);

            await _db.PushSubscriptions.AddAsync(created.Value, cancellationToken);
        }

        // Đồng bộ NotificationSettings.PushNotificationEnabled = true khi user có subscription active
        var setting = await _db.NotificationSettings
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        if (setting is null)
        {
            setting = NotificationSetting.Create(userId);
            await _db.NotificationSettings.AddAsync(setting, cancellationToken);
        }
        else if (!setting.PushNotificationEnabled)
        {
            setting.Update(
                setting.EmailNotificationEnabled,
                push: true,
                setting.SmsNotificationEnabled,
                setting.TaskReminderEnabled,
                setting.ProjectNotificationEnabled,
                setting.MentionNotificationEnabled);
        }

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Đã lưu/cập nhật WebPush Subscription cho User {UserId}.", userId);
    }

    public async Task<int> UnsubscribeAsync(
        Guid userId,
        string? endpoint = null,
        bool preserveSetting = false,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            return 0;

        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            var normalized = endpoint.Trim();
            var existing = await _db.PushSubscriptions
                .FirstOrDefaultAsync(x => x.Endpoint == normalized, cancellationToken);

            if (existing is null)
                return 0;

            if (existing.UserId != userId)
            {
                throw new UnauthorizedAccessException(
                    "Bạn không có quyền hủy đăng ký Web Push thuộc tài khoản khác.");
            }

            var deactivatedCount = 0;
            if (existing.IsActive)
            {
                existing.Deactivate();
                await _db.SaveChangesAsync(cancellationToken);
                deactivatedCount = 1;
            }

            if (!preserveSetting)
            {
                await SyncPushSettingWhenNoActiveDeviceAsync(userId, cancellationToken);
            }

            return deactivatedCount;
        }

        var subscriptions = await _db.PushSubscriptions
            .Where(x => x.UserId == userId && x.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var sub in subscriptions)
        {
            sub.Deactivate();
        }

        if (subscriptions.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        if (!preserveSetting)
        {
            await SyncPushSettingWhenNoActiveDeviceAsync(userId, cancellationToken);
        }

        return subscriptions.Count;
    }

    private async Task SyncPushSettingWhenNoActiveDeviceAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        // Nếu không còn thiết bị nào đang hoạt động -> đồng bộ PushNotificationEnabled = false
        var remainingActive = await _db.PushSubscriptions
            .AsNoTracking()
            .CountAsync(x => x.UserId == userId && x.IsActive, cancellationToken);

        if (remainingActive == 0)
        {
            var setting = await _db.NotificationSettings
                .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

            if (setting is not null && setting.PushNotificationEnabled)
            {
                setting.Update(
                    setting.EmailNotificationEnabled,
                    push: false,
                    setting.SmsNotificationEnabled,
                    setting.TaskReminderEnabled,
                    setting.ProjectNotificationEnabled,
                    setting.MentionNotificationEnabled);
                await _db.SaveChangesAsync(cancellationToken);
            }
        }
    }

    public Task<int> CountActiveSubscriptionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            return Task.FromResult(0);

        return _db.PushSubscriptions
            .AsNoTracking()
            .CountAsync(x => x.UserId == userId && x.IsActive, cancellationToken);
    }

    public bool ShouldSendPush(string? notificationCode)
    {
        if (string.IsNullOrWhiteSpace(notificationCode))
            return false;

        return _options.ImportantCodes.Any(code =>
            string.Equals(code, notificationCode.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public Task<bool> SendPushAsync(
        Guid userId,
        string title,
        string message,
        string? url = null,
        CancellationToken cancellationToken = default)
    {
        var payload = new WebPushPayload(
            Title: title,
            Body: message,
            Url: string.IsNullOrWhiteSpace(url) ? "/notifications" : url,
            Tag: $"manual:{userId:N}",
            NotificationId: Guid.Empty);

        return SendPushPayloadAsync(userId, payload, cancellationToken);
    }

    public async Task<bool> SendPushPayloadAsync(
        Guid userId,
        WebPushPayload payload,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_options.IsConfigured)
            {
                _logger.LogWarning("Bỏ qua gửi Web Push cho User {UserId} vì chưa cấu hình khóa VAPID (WebPush:PublicKey / WebPush:PrivateKey).", userId);
                return false;
            }

            var subscriptions = await _db.PushSubscriptions
                .Where(x => x.UserId == userId && x.IsActive)
                .ToListAsync(cancellationToken);

            if (subscriptions.Count == 0)
            {
                return false;
            }

            var payloadJson = JsonSerializer.Serialize(new
            {
                title = payload.Title,
                body = payload.Body,
                message = payload.Body,
                url = payload.Url,
                tag = payload.Tag,
                notificationId = payload.NotificationId
            }, JsonOptions);

            var deliveredAny = false;
            foreach (var sub in subscriptions)
            {
                var outcome = await _transport.SendAsync(
                    sub.Endpoint,
                    sub.P256dh,
                    sub.Auth,
                    payloadJson,
                    _options.Subject,
                    _options.PublicKey,
                    _options.PrivateKey,
                    cancellationToken);

                switch (outcome)
                {
                    case WebPushSendOutcome.Delivered:
                        sub.MarkDelivered();
                        deliveredAny = true;
                        break;

                    case WebPushSendOutcome.GoneOrNotFound:
                        sub.Deactivate();
                        break;

                    case WebPushSendOutcome.TransientFailure:
                        sub.RecordTransientFailure(_options.MaxFailureCount);
                        break;
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
            return deliveredAny;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Lỗi không mong muốn khi gửi Web Push cho User {UserId}. Không ảnh hưởng nghiệp vụ chính.", userId);
            return false;
        }
    }

    public string GetVapidPublicKey()
        => _options.PublicKey?.Trim() ?? string.Empty;

    public bool IsConfigured()
        => _options.IsConfigured;
}
