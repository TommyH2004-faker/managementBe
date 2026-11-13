
using System.Net;
using EnterpriseTaskManagement.Application.Abstractions.Email;
using EnterpriseTaskManagement.Application.IntergrationEvent.Employee;
using MediatR;
using Microsoft.Extensions.Configuration;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Employee;

public sealed class EmployeeCreatedIntegrationEventHandler
    : INotificationHandler<EmployeeCreatedIntegrationEvent>
{
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;

    public EmployeeCreatedIntegrationEventHandler(
        IEmailService emailService,
        IConfiguration configuration)
    {
        _emailService = emailService;
        _configuration = configuration;
    }

    public Task Handle(
        EmployeeCreatedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var subject = "Thông báo cấp tài khoản nhân viên - Hệ thống Quản lý Công việc";
        var frontendUrl = (_configuration["AppUrls:FrontendBaseUrl"] ?? "http://localhost:5173").TrimEnd('/');
        var loginLink = WebUtility.HtmlEncode($"{frontendUrl}/login");
        var fullName = WebUtility.HtmlEncode(notification.FullName);
        var employeeCode = WebUtility.HtmlEncode(notification.EmployeeCode);
        var departmentName = WebUtility.HtmlEncode(notification.DepartmentName);
        var positionName = WebUtility.HtmlEncode(notification.PositionName);
        var email = WebUtility.HtmlEncode(notification.Email);
        var username = WebUtility.HtmlEncode(notification.Username);
        var temporaryPassword = WebUtility.HtmlEncode(notification.TemporaryPassword);

        var body = $"""
        <!DOCTYPE html>
        <html lang="vi">
        <head>
            <meta charset="UTF-8">
            <meta name="viewport" content="width=device-width, initial-scale=1.0">
            <title>Thông báo tạo tài khoản nhân viên</title>
        </head>

        <body style="
            margin: 0;
            padding: 0;
            background-color: #f4f6f8;
            font-family: Arial, Helvetica, sans-serif;
            color: #333333;
        ">

            <table width="100%" cellpadding="0" cellspacing="0" border="0"
                   style="background-color: #f4f6f8; padding: 40px 20px;">

                <tr>
                    <td align="center">

                        <table width="600" cellpadding="0" cellspacing="0" border="0"
                               style="
                                   max-width: 600px;
                                   width: 100%;
                                   background-color: #ffffff;
                                   border-radius: 12px;
                                   overflow: hidden;
                                   box-shadow: 0 4px 15px rgba(0,0,0,0.08);
                               ">

                            <!-- Header -->
                            <tr>
                                <td style="
                                    background-color: #2563eb;
                                    padding: 28px 35px;
                                    text-align: center;
                                    color: #ffffff;
                                ">
                                    <h1 style="
                                        margin: 0;
                                        font-size: 26px;
                                        font-weight: 600;
                                    ">
                                        Chào mừng bạn đến với hệ thống
                                    </h1>

                                    <p style="
                                        margin: 8px 0 0;
                                        font-size: 15px;
                                        color: #dbeafe;
                                    ">
                                        Tài khoản nhân viên của bạn đã được tạo thành công
                                    </p>
                                </td>
                            </tr>

                            <!-- Greeting -->
                            <tr>
                                <td style="padding: 32px 35px 10px;">

                                    <p style="
                                        margin: 0 0 12px;
                                        font-size: 16px;
                                    ">
                                        Xin chào <strong>{fullName}</strong>,
                                    </p>

                                    <p style="
                                        margin: 0;
                                        font-size: 15px;
                                        line-height: 1.7;
                                        color: #555555;
                                    ">
                                        Tài khoản nhân viên của bạn đã được tạo thành công
                                        trên hệ thống Quản lý Công việc Doanh nghiệp.
                                        Dưới đây là thông tin tài khoản để bạn đăng nhập
                                        và sử dụng hệ thống.
                                    </p>

                                </td>
                            </tr>

                            <!-- Employee Information -->
                            <tr>
                                <td style="padding: 20px 35px 10px;">

                                    <h2 style="
                                        margin: 0 0 15px;
                                        font-size: 18px;
                                        color: #1f2937;
                                    ">
                                        Thông tin nhân viên
                                    </h2>

                                    <table width="100%" cellpadding="0" cellspacing="0" border="0"
                                           style="
                                               background-color: #f8fafc;
                                               border-radius: 8px;
                                               border: 1px solid #e5e7eb;
                                           ">

                                        <tr>
                                            <td style="
                                                padding: 12px 16px;
                                                color: #6b7280;
                                                width: 40%;
                                            ">
                                                Mã nhân viên
                                            </td>

                                            <td style="
                                                padding: 12px 16px;
                                                font-weight: 600;
                                                color: #111827;
                                            ">
                                                {employeeCode}
                                            </td>
                                        </tr>

                                        <tr>
                                            <td style="
                                                padding: 12px 16px;
                                                color: #6b7280;
                                                border-top: 1px solid #e5e7eb;
                                            ">
                                                Phòng ban
                                            </td>

                                            <td style="
                                                padding: 12px 16px;
                                                font-weight: 600;
                                                color: #111827;
                                                border-top: 1px solid #e5e7eb;
                                            ">
                                                {departmentName}
                                            </td>
                                        </tr>

                                        <tr>
                                            <td style="
                                                padding: 12px 16px;
                                                color: #6b7280;
                                                border-top: 1px solid #e5e7eb;
                                            ">
                                                Chức vụ
                                            </td>

                                            <td style="
                                                padding: 12px 16px;
                                                font-weight: 600;
                                                color: #111827;
                                                border-top: 1px solid #e5e7eb;
                                            ">
                                                {positionName}
                                            </td>
                                        </tr>

                                        <tr>
                                            <td style="
                                                padding: 12px 16px;
                                                color: #6b7280;
                                                border-top: 1px solid #e5e7eb;
                                            ">
                                                Email
                                            </td>

                                            <td style="
                                                padding: 12px 16px;
                                                color: #111827;
                                                border-top: 1px solid #e5e7eb;
                                            ">
                                                {email}
                                            </td>
                                        </tr>

                                    </table>

                                </td>
                            </tr>

                            <!-- Login Information -->
                            <tr>
                                <td style="padding: 25px 35px 10px;">

                                    <h2 style="
                                        margin: 0 0 15px;
                                        font-size: 18px;
                                        color: #1f2937;
                                    ">
                                        Thông tin đăng nhập
                                    </h2>

                                    <table width="100%" cellpadding="0" cellspacing="0" border="0"
                                           style="
                                               background-color: #eff6ff;
                                               border: 1px solid #bfdbfe;
                                               border-radius: 8px;
                                           ">

                                        <tr>
                                            <td style="
                                                padding: 15px 18px;
                                                color: #374151;
                                                width: 40%;
                                            ">
                                                Tên đăng nhập
                                            </td>

                                            <td style="
                                                padding: 15px 18px;
                                                font-weight: 700;
                                                color: #1d4ed8;
                                            ">
                                                {username}
                                            </td>
                                        </tr>

                                        <tr>
                                            <td style="
                                                padding: 15px 18px;
                                                color: #374151;
                                                border-top: 1px solid #bfdbfe;
                                            ">
                                                Mật khẩu tạm thời
                                            </td>

                                            <td style="
                                                padding: 15px 18px;
                                                font-weight: 700;
                                                color: #1d4ed8;
                                                border-top: 1px solid #bfdbfe;
                                                font-family: monospace;
                                                font-size: 15px;
                                            ">
                                                {temporaryPassword}
                                            </td>
                                        </tr>

                                    </table>

                                    <div style="text-align: center; margin: 26px 0 8px;">
                                        <a href="{loginLink}"
                                           style="
                                               display: inline-block;
                                               background-color: #2563eb;
                                               color: #ffffff;
                                               text-decoration: none;
                                               font-size: 15px;
                                               font-weight: 600;
                                               padding: 14px 32px;
                                               border-radius: 8px;
                                           ">
                                            Đăng nhập hệ thống ngay
                                        </a>
                                    </div>

                                </td>
                            </tr>

                            <!-- Security Warning -->
                            <tr>
                                <td style="padding: 25px 35px 10px;">

                                    <table width="100%" cellpadding="0" cellspacing="0" border="0"
                                           style="
                                               background-color: #fff7ed;
                                               border: 1px solid #fed7aa;
                                               border-radius: 8px;
                                           ">

                                        <tr>
                                            <td style="
                                                padding: 16px 18px;
                                                color: #9a3412;
                                                font-size: 14px;
                                                line-height: 1.6;
                                            ">
                                                <strong>⚠️ Lưu ý bảo mật</strong><br>

                                                Đây là mật khẩu tạm thời được hệ thống
                                                cấp cho bạn. Vui lòng đăng nhập và đổi
                                                mật khẩu ngay sau lần đăng nhập đầu tiên
                                                để đảm bảo an toàn cho tài khoản.
                                            </td>
                                        </tr>

                                    </table>

                                </td>
                            </tr>

                            <!-- Next Steps -->
                            <tr>
                                <td style="padding: 25px 35px 30px;">

                                    <h2 style="
                                        margin: 0 0 12px;
                                        font-size: 18px;
                                        color: #1f2937;
                                    ">
                                        Bạn cần làm gì tiếp theo?
                                    </h2>

                                    <ol style="
                                        margin: 0;
                                        padding-left: 22px;
                                        color: #555555;
                                        font-size: 15px;
                                        line-height: 1.8;
                                    ">
                                        <li>
                                            Truy cập vào hệ thống Quản lý Công việc Doanh nghiệp.
                                        </li>

                                        <li>
                                            Đăng nhập bằng tên đăng nhập và mật khẩu tạm thời
                                            được cung cấp trong email này.
                                        </li>

                                        <li>
                                            Đổi mật khẩu ngay sau khi đăng nhập lần đầu.
                                        </li>

                                        <li>
                                            Kiểm tra và cập nhật thông tin hồ sơ cá nhân
                                            của bạn nếu cần thiết.
                                        </li>
                                    </ol>

                                </td>
                            </tr>

                            <!-- Footer -->
                            <tr>
                                <td style="
                                    background-color: #f8fafc;
                                    padding: 22px 35px;
                                    text-align: center;
                                    border-top: 1px solid #e5e7eb;
                                ">

                                    <p style="
                                        margin: 0 0 6px;
                                        font-size: 13px;
                                        color: #6b7280;
                                    ">
                                        Đây là email được gửi tự động từ hệ thống.
                                        Vui lòng không trả lời trực tiếp email này.
                                    </p>

                                    <p style="
                                        margin: 0;
                                        font-size: 12px;
                                        color: #9ca3af;
                                    ">
                                        Hệ thống Quản lý Công việc Doanh nghiệp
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

        return _emailService.SendEmailAsync(
            notification.Email,
            subject,
            body,
            cancellationToken);
    }
}

