using System.Net;
using EnterpriseTaskManagement.Application.Abstractions.Email;
using EnterpriseTaskManagement.Application.IntegrationEvents.User;
using MediatR;
using Microsoft.Extensions.Configuration;

namespace EnterpriseTaskManagement.Application.Features.HandlerEvents.User.Forgotpassword;

public class ForgotpasswordIntergrationEventHandle : INotificationHandler<ForgotPasswordIntegrationEvent>
{
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;

    public ForgotpasswordIntergrationEventHandle(
        IEmailService emailService,
        IConfiguration configuration)
    {
        _emailService = emailService;
        _configuration = configuration;
    }

    public async Task Handle(ForgotPasswordIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var frontendUrl = (_configuration["AppUrls:FrontendBaseUrl"] ?? "http://localhost:5173").TrimEnd('/');
        var resetUrl =
            $"{frontendUrl}/reset-password?token={Uri.EscapeDataString(notification.ResetToken)}&email={Uri.EscapeDataString(notification.Email)}";
        var encodedResetLink = WebUtility.HtmlEncode(resetUrl);
        var encodedEmail = WebUtility.HtmlEncode(notification.Email);

        var body = $"""
            <!DOCTYPE html>
            <html lang="vi">
            <head>
                <meta charset="UTF-8">
                <meta name="viewport" content="width=device-width, initial-scale=1.0">
                <title>Đặt lại mật khẩu tài khoản</title>
            </head>
            <body style="margin:0;padding:0;background:#f4f6f8;font-family:Arial,Helvetica,sans-serif;color:#1f2937;">
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f4f6f8;padding:32px 16px;">
                    <tr>
                        <td align="center">
                            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:600px;background:#ffffff;border-radius:12px;overflow:hidden;box-shadow:0 4px 14px rgba(0,0,0,0.06);">
                                <tr>
                                    <td style="background:#1d4ed8;padding:28px 32px;color:#ffffff;text-align:center;">
                                        <h1 style="margin:0;font-size:24px;font-weight:700;">Đặt lại mật khẩu</h1>
                                        <p style="margin:8px 0 0;color:#dbeafe;font-size:14px;">Hệ thống Quản lý Công việc Doanh nghiệp</p>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding:32px;">
                                        <p style="margin:0 0 14px;font-size:15px;">Xin chào <strong>{encodedEmail}</strong>,</p>
                                        <p style="margin:0 0 20px;font-size:15px;line-height:1.6;color:#4b5563;">Chúng tôi vừa nhận được yêu cầu đặt lại mật khẩu cho tài khoản của bạn. Vui lòng nhấn vào nút bên dưới để tạo mật khẩu mới:</p>
                                        <div style="text-align:center;margin:28px 0;">
                                            <a href="{encodedResetLink}" style="display:inline-block;background:#2563eb;color:#ffffff;text-decoration:none;font-size:15px;font-weight:600;padding:13px 28px;border-radius:8px;">Đặt lại mật khẩu mới</a>
                                        </div>
                                        <p style="margin:0 0 14px;font-size:13px;color:#4b5563;line-height:1.6;">
                                            Liên kết có hiệu lực trong <strong>30 phút</strong> và chỉ sử dụng được một lần.
                                        </p>
                                        <p style="margin:0;font-size:13px;color:#9a3412;background:#fff7ed;border:1px solid #fed7aa;border-radius:8px;padding:12px 14px;line-height:1.6;">
                                            <strong>Lưu ý bảo mật:</strong> Nếu bạn không gửi yêu cầu này, hãy bỏ qua email. Mật khẩu hiện tại của bạn vẫn giữ nguyên an toàn.
                                        </p>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="background:#f8fafc;padding:18px 32px;text-align:center;border-top:1px solid #e5e7eb;font-size:12px;color:#6b7280;">
                                        Email tự động từ Hệ thống Quản lý Công việc Doanh nghiệp. Vui lòng không trả lời email này.
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                </table>
            </body>
            </html>
            """;

        await _emailService.SendEmailAsync(
            notification.Email,
            "Đặt lại mật khẩu tài khoản",
            body,
            cancellationToken);
    }
}
