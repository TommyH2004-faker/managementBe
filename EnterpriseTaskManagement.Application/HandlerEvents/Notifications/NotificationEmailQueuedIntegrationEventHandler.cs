using System.Net;
using EnterpriseTaskManagement.Application.Abstractions.Email;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.IntergrationEvent.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Notifications;

public sealed class NotificationEmailQueuedIntegrationEventHandler
    : INotificationHandler<NotificationEmailQueuedIntegrationEvent>
{
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<NotificationEmailQueuedIntegrationEventHandler> _logger;
    private readonly INotificationRepository? _notificationRepository;
    private readonly EmailSettings _emailSettings;
    private readonly NotificationOptions _notificationOptions;

    public NotificationEmailQueuedIntegrationEventHandler(
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<NotificationEmailQueuedIntegrationEventHandler> logger,
        INotificationRepository? notificationRepository = null,
        IOptions<EmailSettings>? emailSettings = null,
        IOptions<NotificationOptions>? notificationOptions = null)
    {
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
        _notificationRepository = notificationRepository;
        _emailSettings = emailSettings?.Value ?? new EmailSettings();
        _notificationOptions = notificationOptions?.Value ?? new NotificationOptions();
    }

    public async Task Handle(
        NotificationEmailQueuedIntegrationEvent evt,
        CancellationToken cancellationToken)
    {
        if (!_notificationOptions.EmailEnabled)
            return;

        if (!NotificationSettingPolicy.IsDeliverableExternalEmail(evt.RecipientEmail))
        {
            _logger.LogDebug(
                "Skipped external notification email for non-deliverable address {Email} (NotificationId={NotificationId}).",
                evt.RecipientEmail,
                evt.NotificationId);
            return;
        }

        if (string.IsNullOrWhiteSpace(_emailSettings.Host) ||
            string.IsNullOrWhiteSpace(_emailSettings.Username) ||
            string.IsNullOrWhiteSpace(_emailSettings.Password))
        {
            _logger.LogInformation(
                "Skipped sending notification email '{Title}' to {Email} because EmailSettings SMTP is not configured.",
                evt.Title,
                evt.RecipientEmail);
            return;
        }

        // Nếu người nhận đã kịp mở web và đọc thông báo này trước khi Outbox chạy -> không gửi mail thừa
        if (_notificationRepository is not null && evt.NotificationId != Guid.Empty)
        {
            var unread = await _notificationRepository.GetUnreadRecipientsForUpdateAsync(
                evt.RecipientUserId,
                evt.NotificationId,
                kind: null,
                cancellationToken);

            if (unread.Count == 0)
            {
                _logger.LogDebug(
                    "Skipped notification email because NotificationId={NotificationId} was already read by UserId={UserId}.",
                    evt.NotificationId,
                    evt.RecipientUserId);
                return;
            }
        }

        var frontendUrl = (_configuration["AppUrls:FrontendBaseUrl"] ?? "http://localhost:5173").TrimEnd('/');
        var normalizedPath = string.IsNullOrWhiteSpace(evt.DeepLinkPath)
            ? "/notifications"
            : evt.DeepLinkPath.StartsWith('/')
                ? evt.DeepLinkPath
                : $"/{evt.DeepLinkPath}";

        var actionLink = WebUtility.HtmlEncode($"{frontendUrl}{normalizedPath}");
        var settingsLink = WebUtility.HtmlEncode($"{frontendUrl}/settings?tab=notifications");
        var recipientName = WebUtility.HtmlEncode(
            string.IsNullOrWhiteSpace(evt.RecipientFullName) ? "bạn" : evt.RecipientFullName);
        var safeTitle = WebUtility.HtmlEncode(evt.Title);
        var safeContent = WebUtility.HtmlEncode(evt.Content);
        var safeSender = WebUtility.HtmlEncode(
            string.IsNullOrWhiteSpace(evt.SenderName) ? "Hệ thống MH Work" : evt.SenderName);
        var formattedTime = WebUtility.HtmlEncode(
            NotificationTimeFormatter.FormatDateTime(evt.CreatedAtUtc, _notificationOptions.DisplayTimeZone));

        var subject = $"[MH Work] {evt.Title}";

        var htmlBody = $"""
        <!DOCTYPE html>
        <html lang="vi">
        <head>
            <meta charset="UTF-8">
            <meta name="viewport" content="width=device-width, initial-scale=1.0">
            <title>{safeTitle}</title>
        </head>
        <body style="margin:0;padding:0;background-color:#f4f6f8;font-family:Arial,Helvetica,sans-serif;color:#1f2937;">
            <table width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#f4f6f8;padding:32px 16px;">
                <tr>
                    <td align="center">
                        <table width="600" cellpadding="0" cellspacing="0" border="0"
                               style="max-width:600px;width:100%;background-color:#ffffff;border-radius:12px;overflow:hidden;box-shadow:0 4px 14px rgba(0,0,0,0.07);">
                            <tr>
                                <td style="background-color:#2563eb;padding:22px 30px;color:#ffffff;">
                                    <div style="font-size:13px;letter-spacing:0.5px;color:#dbeafe;text-transform:uppercase;font-weight:600;">
                                        MH Work &bull; Thông báo công việc
                                    </div>
                                    <h1 style="margin:6px 0 0;font-size:21px;font-weight:700;line-height:1.35;">
                                        {safeTitle}
                                    </h1>
                                </td>
                            </tr>
                            <tr>
                                <td style="padding:28px 30px 20px;">
                                    <p style="margin:0 0 14px;font-size:15px;">
                                        Xin chào <strong>{recipientName}</strong>,
                                    </p>
                                    <div style="background-color:#f8fafc;border-left:4px solid #2563eb;border-radius:6px;padding:16px 18px;margin:0 0 18px;">
                                        <p style="margin:0;font-size:15px;line-height:1.6;color:#111827;">
                                            {safeContent}
                                        </p>
                                    </div>
                                    <p style="margin:0 0 22px;font-size:13px;color:#6b7280;">
                                        Người thực hiện: <strong>{safeSender}</strong> &bull; Thời gian: <strong>{formattedTime}</strong>
                                    </p>
                                    <div style="text-align:center;margin:24px 0 10px;">
                                        <a href="{actionLink}"
                                           style="display:inline-block;background-color:#2563eb;color:#ffffff;text-decoration:none;font-weight:600;font-size:15px;padding:12px 26px;border-radius:8px;">
                                            Mở trên MH Work
                                        </a>
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td style="background-color:#f8fafc;padding:18px 30px;text-align:center;border-top:1px solid #e5e7eb;">
                                    <p style="margin:0 0 6px;font-size:12px;color:#6b7280;">
                                        Email này được gửi vì bạn có thông báo quan trọng khi không trực tuyến trên MH Work.
                                    </p>
                                    <p style="margin:0;font-size:12px;color:#9ca3af;">
                                        Bạn có thể bật/tắt thông báo Email bất kỳ lúc nào tại
                                        <a href="{settingsLink}" style="color:#2563eb;text-decoration:none;">Cài đặt thông báo</a>.
                                    </p>
                                </td>
                            </tr>
                        </table>
                    </td>
                </tr>
            </table>
        </body>
        </html>
        """;

        await _emailService.SendEmailAsync(evt.RecipientEmail, subject, htmlBody, cancellationToken);
    }
}
