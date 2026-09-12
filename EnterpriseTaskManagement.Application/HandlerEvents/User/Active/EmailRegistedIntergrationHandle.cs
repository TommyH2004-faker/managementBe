using EnterpriseTaskManagement.Application.Abstractions.Email;
using EnterpriseTaskManagement.Application.Repositories;
using MediatR;
using Microsoft.Extensions.Configuration;
using System.Net;

namespace EnterpriseTaskManagement.Domain.Events.User.Active;
public class EmailRegistedIntergrationHandle : INotificationHandler<EmailRegistedIntergrationEvent>
{
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;

    public EmailRegistedIntergrationHandle(
        IEmailService emailService,
        IConfiguration configuration)
    {
        _emailService = emailService;
        _configuration = configuration;
    }

        public async Task Handle(
            EmailRegistedIntergrationEvent notification,
            CancellationToken cancellationToken)
        {
            var frontendUrl = _configuration["AppUrls:FrontendBaseUrl"]
                ?? "http://localhost:5173";

            var activationLink =
                $"{frontendUrl.TrimEnd('/')}/verify-email" +
                $"?email={Uri.EscapeDataString(notification.Email)}" +
                $"&code={Uri.EscapeDataString(notification.VerificationCode)}";

            var encodedEmail = WebUtility.HtmlEncode(notification.Email);
            var encodedUsername = WebUtility.HtmlEncode(notification.Username);
            var encodedCode = WebUtility.HtmlEncode(notification.VerificationCode);
            var encodedActivationLink = WebUtility.HtmlEncode(activationLink);

            var body = $"""
                <!DOCTYPE html>
                <html lang="vi">
                <head>
                    <meta charset="UTF-8">
                    <meta name="viewport" content="width=device-width, initial-scale=1.0">
                    <title>Kích hoạt tài khoản</title>
                </head>
                <body style="margin:0;padding:0;background:#eef3f7;color:#17212b;font-family:Arial,Helvetica,sans-serif;">
                    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#eef3f7;padding:32px 16px;">
                        <tr>
                            <td align="center">
                                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:600px;background:#ffffff;border-radius:16px;overflow:hidden;">
                                    <tr>
                                        <td style="background:#123b52;padding:36px 36px 32px;color:#ffffff;">
                                            <div style="font-size:12px;letter-spacing:1.5px;text-transform:uppercase;color:#9dd7d0;font-weight:bold;">Enterprise Task Management</div>
                                            <h1 style="margin:16px 0 10px;font-size:30px;line-height:1.2;">Kích hoạt tài khoản</h1>
                                            <p style="margin:0;color:#d9edf0;font-size:16px;line-height:1.6;">Chỉ còn một bước nữa để bắt đầu sử dụng hệ thống.</p>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="padding:36px;">
                                            <p style="margin:0 0 14px;font-size:17px;line-height:1.6;">Xin chào <strong>{encodedEmail}</strong>,</p>
                                            <p style="margin:0 0 26px;color:#52616b;font-size:15px;line-height:1.7;">Tài khoản của bạn đã được tạo. Hãy xác nhận địa chỉ email để hoàn tất đăng ký và đăng nhập vào hệ thống.</p>

                                            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f2f8f7;border:1px solid #c9e4df;border-radius:12px;margin-bottom:28px;">
                                                <tr>
                                                    <td style="padding:18px 20px;color:#52616b;font-size:14px;border-bottom:1px solid #dcece9;">Tên đăng nhập</td>
                                                    <td align="right" style="padding:18px 20px;color:#123b52;font-size:16px;font-weight:bold;border-bottom:1px solid #dcece9;">{encodedUsername}</td>
                                                </tr>
                                                <tr>
                                                    <td style="padding:18px 20px;color:#52616b;font-size:14px;">Email</td>
                                                    <td align="right" style="padding:18px 20px;color:#123b52;font-size:14px;">{encodedEmail}</td>
                                                </tr>
                                            </table>

                                            <div style="text-align:center;margin:30px 0;">
                                                <a href="{encodedActivationLink}" style="display:inline-block;background:#0f766e;color:#ffffff;text-decoration:none;font-size:16px;font-weight:bold;padding:15px 30px;border-radius:8px;">Kích hoạt tài khoản</a>
                                            </div>

                                            <p style="margin:0 0 10px;color:#52616b;font-size:14px;line-height:1.7;">Nếu nút trên không hoạt động, bạn có thể nhập mã xác thực sau:</p>
                                            <div style="background:#f7f9fa;border:1px dashed #b8c7ce;border-radius:8px;text-align:center;padding:16px;font-size:25px;letter-spacing:7px;font-weight:bold;color:#123b52;">{encodedCode}</div>
                                            <p style="margin:24px 0 0;color:#87949c;font-size:13px;line-height:1.6;">Liên kết này chỉ dùng để xác nhận email của bạn. Nếu bạn không thực hiện đăng ký, hãy bỏ qua email này.</p>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="padding:20px 36px;background:#f7f9fa;color:#87949c;font-size:12px;line-height:1.6;text-align:center;">Email tự động từ Enterprise Task Management. Vui lòng không trả lời email này.</td>
                                    </tr>
                                </table>
                            </td>
                        </tr>
                    </table>
                </body>
                </html>
                """;

            await _emailService.SendRegistrationEmailAsync(
                notification.Email,
                "Kích hoạt tài khoản",
                body,
                cancellationToken);
        }

}