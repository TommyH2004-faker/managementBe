using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.API.Controllers;

public sealed record PushSubscribeRequest(
    string Endpoint,
    string P256dh,
    string Auth);

public sealed record PushUnsubscribeRequest(
    string? Endpoint = null,
    bool PreserveSetting = false);

[Authorize]
[Authorize(Policy = PermissionConstants.User.ViewDetail)]
[Route("api/push")]
public sealed class PushController : ApiController
{
    private readonly IWebPushService _webPushService;
    private readonly ICurrentUser _currentUser;
    private readonly WebPushOptions _webPushOptions;

    public PushController(
        IWebPushService webPushService,
        ICurrentUser currentUser,
        IOptions<WebPushOptions>? webPushOptions = null)
    {
        _webPushService = webPushService;
        _currentUser = currentUser;
        _webPushOptions = webPushOptions?.Value ?? new WebPushOptions();
    }

    private IActionResult DisabledNotFound() => NotFound(new
    {
        isSuccess = false,
        statusCode = StatusCodes.Status404NotFound,
        code = "WebPush.Disabled",
        message = "Tính năng Web Push hiện đang được tắt trên hệ thống."
    });

    /// <summary>GET /api/push/public-key — Lấy VAPID Public Key (yêu cầu đăng nhập).</summary>
    [HttpGet("public-key")]
    public IActionResult GetPublicKey()
    {
        if (!_webPushOptions.Enabled)
            return DisabledNotFound();

        var publicKey = _webPushService.GetVapidPublicKey();
        return Ok(new
        {
            publicKey,
            configured = _webPushService.IsConfigured()
        });
    }

    /// <summary>GET /api/push/status — Kiểm tra số thiết bị đang đăng ký Web Push của user hiện tại.</summary>
    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(CancellationToken cancellationToken)
    {
        if (!_webPushOptions.Enabled)
            return DisabledNotFound();

        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return Unauthorized();

        var activeSubscriptions = await _webPushService.CountActiveSubscriptionsAsync(userId, cancellationToken);
        return Ok(new
        {
            configured = _webPushService.IsConfigured(),
            activeSubscriptions,
            hasActiveSubscription = activeSubscriptions > 0
        });
    }

    /// <summary>POST /api/push/subscribe — Đăng ký / cập nhật (upsert theo Endpoint) thiết bị nhận Web Push.</summary>
    [HttpPost("subscribe")]
    public async Task<IActionResult> Subscribe(
        [FromBody] PushSubscribeRequest request,
        CancellationToken cancellationToken)
    {
        if (!_webPushOptions.Enabled)
            return DisabledNotFound();

        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Endpoint) ||
            string.IsNullOrWhiteSpace(request.P256dh) ||
            string.IsNullOrWhiteSpace(request.Auth))
        {
            return BadRequest(new { message = "Thiếu thông tin endpoint, p256dh hoặc auth cho Web Push." });
        }

        var userAgent = Request.Headers.UserAgent.ToString();
        await _webPushService.SaveSubscriptionAsync(
            userId,
            request.Endpoint,
            request.P256dh,
            request.Auth,
            userAgent,
            cancellationToken);

        var activeCount = await _webPushService.CountActiveSubscriptionsAsync(userId, cancellationToken);
        return Ok(new
        {
            message = "Đăng ký nhận thông báo đẩy thành công.",
            activeSubscriptions = activeCount
        });
    }

    /// <summary>POST /api/push/unsubscribe — Hủy đăng ký Web Push theo Endpoint (hoặc tất cả thiết bị của user).</summary>
    [HttpPost("unsubscribe")]
    public async Task<IActionResult> Unsubscribe(
        [FromBody] PushUnsubscribeRequest? request,
        CancellationToken cancellationToken)
    {
        if (!_webPushOptions.Enabled)
            return DisabledNotFound();

        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return Unauthorized();

        try
        {
            var deactivated = await _webPushService.UnsubscribeAsync(
                userId,
                request?.Endpoint,
                request?.PreserveSetting ?? false,
                cancellationToken);
            var activeCount = await _webPushService.CountActiveSubscriptionsAsync(userId, cancellationToken);

            return Ok(new
            {
                message = "Đã tắt thông báo đẩy trên thiết bị.",
                deactivated,
                activeSubscriptions = activeCount
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                code = "Push.UnsubscribeForbidden",
                message = ex.Message
            });
        }
    }
}
