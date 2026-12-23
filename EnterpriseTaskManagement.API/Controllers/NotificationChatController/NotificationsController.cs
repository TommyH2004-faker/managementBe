using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Command.MarkAllNotificationsReadCommand;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Command.MarkNotificationReadCommand;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetNotificationsQuery;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetSystemNotificationsQuery;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetUnreadCountQuery;
using EnterpriseTaskManagement.Application.Features.Notifications;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.API.Controllers;

public sealed record PushSubscriptionApiRequest(
    string Endpoint,
    string? P256dh,
    string? Auth);

public sealed record PushTestApiRequest(
    string? Title,
    string? Message);

public sealed record UpdateNotificationSettingsRequest(
    bool TaskReminderEnabled,
    bool ProjectNotificationEnabled,
    bool MentionNotificationEnabled,
    bool? PushNotificationEnabled = null,
    bool? EmailNotificationEnabled = null);

[Authorize]
[Authorize(Policy = PermissionConstants.User.ViewDetail)]
[Route("api/notifications")]
public sealed class NotificationsController : ApiController
{
    private readonly IMediator _mediator;
    private readonly IWebPushService _webPushService;
    private readonly ICurrentUser _currentUser;
    private readonly ApplicationDbContext _db;
    private readonly WebPushOptions _webPushOptions;

    public NotificationsController(
        IMediator mediator,
        IWebPushService webPushService,
        ICurrentUser currentUser,
        ApplicationDbContext db,
        IOptions<WebPushOptions>? webPushOptions = null)
    {
        _mediator = mediator;
        _webPushService = webPushService;
        _currentUser = currentUser;
        _db = db;
        _webPushOptions = webPushOptions?.Value ?? new WebPushOptions();
    }

    private IActionResult PushDisabledNotFound() => NotFound(new
    {
        isSuccess = false,
        statusCode = StatusCodes.Status404NotFound,
        code = "WebPush.Disabled",
        message = "Tính năng Web Push hiện đang được tắt trên hệ thống."
    });

    private static string NormalizeKind(string? kind)
        => string.Equals(kind, "mention", StringComparison.OrdinalIgnoreCase)
            ? "mention"
            : "general";

    [HttpGet]
    public async Task<IActionResult> GetList(
        [FromQuery] string? kind,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetNotificationsQuery(NormalizeKind(kind), page, pageSize),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetUnreadCountQuery(), cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new MarkNotificationReadCommand(id),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(
        [FromQuery] string? kind,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new MarkAllNotificationsReadCommand(NormalizeKind(kind)),
            cancellationToken);

        return HandleResult(result);
    }
    
    [HttpGet("system")]
    [Authorize(Policy = PermissionConstants.AuditLog.View)]
    public async Task<IActionResult> GetSystemNotifications(
        [FromQuery] string? kind = "general",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAdmin)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                isSuccess = false,
                statusCode = StatusCodes.Status403Forbidden,
                code = "Notification.SystemAdminRequired",
                message = "Chỉ Quản trị viên mới có quyền xem danh sách thông báo toàn hệ thống."
            });
        }

        var result = await _mediator.Send(
            new GetSystemNotificationsQuery(kind, page, pageSize),
            cancellationToken);

        return HandleResult(result);
    }

    /// <summary>
    /// Đăng ký Web Push Subscription từ Service Worker của trình duyệt.
    /// POST /api/notifications/push/subscribe
    /// </summary>
    [HttpPost("push/subscribe")]
    public async Task<IActionResult> SubscribePush(
        [FromBody] PushSubscriptionApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!_webPushOptions.Enabled)
            return PushDisabledNotFound();

        if (_currentUser.UserId is null)
        {
            return Unauthorized();
        }

        await _webPushService.SaveSubscriptionAsync(
            _currentUser.UserId.Value,
            request.Endpoint,
            request.P256dh,
            request.Auth,
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(new { message = "Đăng ký nhận thông báo đẩy Web Push thành công." });
    }

    /// <summary>
    /// Lấy VAPID Public Key để cấu hình PushManager phía client (yêu cầu đăng nhập).
    /// GET /api/notifications/push/public-key
    /// </summary>
    [HttpGet("push/public-key")]
    public IActionResult GetVapidPublicKey()
    {
        if (!_webPushOptions.Enabled)
            return PushDisabledNotFound();

        var publicKey = _webPushService.GetVapidPublicKey();
        return Ok(new { publicKey, configured = _webPushService.IsConfigured() });
    }

    /// <summary>
    /// Lấy cài đặt thông báo của tài khoản hiện tại.
    /// GET /api/notifications/settings
    /// </summary>
    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return Unauthorized();

        var setting = await _db.NotificationSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        // S12: Khi WebPush:Enabled = false -> bỏ các trường push khỏi response settings
        if (!_webPushOptions.Enabled)
        {
            return Ok(new
            {
                emailNotificationEnabled = setting?.EmailNotificationEnabled ?? true,
                taskReminderEnabled = setting?.TaskReminderEnabled ?? true,
                projectNotificationEnabled = setting?.ProjectNotificationEnabled ?? true,
                mentionNotificationEnabled = setting?.MentionNotificationEnabled ?? true
            });
        }

        var activeSubscriptions = await _webPushService.CountActiveSubscriptionsAsync(userId, cancellationToken);

        var pushPreferenceEnabled = setting?.PushNotificationEnabled ?? false;
        var pushEnabled = pushPreferenceEnabled && activeSubscriptions > 0;
        return Ok(new
        {
            emailNotificationEnabled = setting?.EmailNotificationEnabled ?? true,
            pushNotificationEnabled = pushEnabled,
            pushPreferenceEnabled,
            hasActivePushSubscription = activeSubscriptions > 0,
            activePushSubscriptions = activeSubscriptions,
            webPushConfigured = _webPushService.IsConfigured(),
            taskReminderEnabled = setting?.TaskReminderEnabled ?? true,
            projectNotificationEnabled = setting?.ProjectNotificationEnabled ?? true,
            mentionNotificationEnabled = setting?.MentionNotificationEnabled ?? true
        });
    }

    /// <summary>
    /// Cập nhật cài đặt thông báo của tài khoản hiện tại.
    /// PUT /api/notifications/settings
    /// </summary>
    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings(
        [FromBody] UpdateNotificationSettingsRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return Unauthorized();

        var setting = await _db.NotificationSettings
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        var effectiveEmailEnabled =
            request.EmailNotificationEnabled ??
            setting?.EmailNotificationEnabled ??
            true;

        if (!_webPushOptions.Enabled)
        {
            if (setting is null)
            {
                setting = NotificationSetting.Create(userId);
                setting.Update(
                    email: effectiveEmailEnabled,
                    push: false,
                    sms: false,
                    reminder: request.TaskReminderEnabled,
                    project: request.ProjectNotificationEnabled,
                    mention: request.MentionNotificationEnabled);
                await _db.NotificationSettings.AddAsync(setting, cancellationToken);
            }
            else
            {
                setting.Update(
                    email: effectiveEmailEnabled,
                    push: setting.PushNotificationEnabled,
                    sms: setting.SmsNotificationEnabled,
                    reminder: request.TaskReminderEnabled,
                    project: request.ProjectNotificationEnabled,
                    mention: request.MentionNotificationEnabled);
            }

            await _db.SaveChangesAsync(cancellationToken);

            return Ok(new
            {
                emailNotificationEnabled = setting.EmailNotificationEnabled,
                taskReminderEnabled = setting.TaskReminderEnabled,
                projectNotificationEnabled = setting.ProjectNotificationEnabled,
                mentionNotificationEnabled = setting.MentionNotificationEnabled,
                message = "Đã lưu cài đặt thông báo thành công."
            });
        }

        var activeSubscriptions = await _webPushService.CountActiveSubscriptionsAsync(userId, cancellationToken);
        var requestedPush = request.PushNotificationEnabled ?? false;
        var effectivePushEnabled = requestedPush && activeSubscriptions > 0;

        if (setting is null)
        {
            setting = NotificationSetting.Create(userId);
            setting.Update(
                email: effectiveEmailEnabled,
                push: effectivePushEnabled,
                sms: false,
                reminder: request.TaskReminderEnabled,
                project: request.ProjectNotificationEnabled,
                mention: request.MentionNotificationEnabled);
            await _db.NotificationSettings.AddAsync(setting, cancellationToken);
        }
        else
        {
            setting.Update(
                email: effectiveEmailEnabled,
                push: effectivePushEnabled,
                sms: setting.SmsNotificationEnabled,
                reminder: request.TaskReminderEnabled,
                project: request.ProjectNotificationEnabled,
                mention: request.MentionNotificationEnabled);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            emailNotificationEnabled = setting.EmailNotificationEnabled,
            pushNotificationEnabled = effectivePushEnabled,
            pushPreferenceEnabled = setting.PushNotificationEnabled,
            hasActivePushSubscription = activeSubscriptions > 0,
            activePushSubscriptions = activeSubscriptions,
            webPushConfigured = _webPushService.IsConfigured(),
            taskReminderEnabled = setting.TaskReminderEnabled,
            projectNotificationEnabled = setting.ProjectNotificationEnabled,
            mentionNotificationEnabled = setting.MentionNotificationEnabled,
            message = requestedPush && activeSubscriptions == 0
                ? "Chưa có thiết bị nào đăng ký Web Push nên công tắc thông báo đẩy chưa thể bật."
                : "Đã lưu cài đặt thông báo thành công."
        });
    }

    /// <summary>
    /// Gửi thông báo đẩy thử nghiệm tới thiết bị của người dùng hiện tại.
    /// POST /api/notifications/push/test
    /// </summary>
    [HttpPost("push/test")]
    public async Task<IActionResult> SendTestPush(
        [FromBody] PushTestApiRequest? request,
        CancellationToken cancellationToken)
    {
        if (!_webPushOptions.Enabled)
            return PushDisabledNotFound();

        if (_currentUser.UserId is null)
        {
            return Unauthorized();
        }

        var success = await _webPushService.SendPushAsync(
            _currentUser.UserId.Value,
            request?.Title ?? "Thông báo hệ thống Enterprise Task Management",
            request?.Message ?? "Bạn vừa kích hoạt thành công tính năng Web Push Notification trên thiết bị này!",
            url: "/notifications",
            cancellationToken);

        return Ok(new
        {
            success,
            message = success
                ? "Đã gửi thông báo đẩy thành công tới thiết bị của bạn."
                : "Chưa tìm thấy thiết bị nào được đăng ký Push cho tài khoản này."
        });
    }
}