using EnterpriseTaskManagement.Application.Abstractions.Email;
using EnterpriseTaskManagement.Application.Common.Settings;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EnterpriseTaskManagement.Infrastructure.Email;

public sealed class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IOptions<EmailSettings> options,
        ILogger<EmailService> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        var host = _settings.Host?.Trim() ?? string.Empty;
        var username = _settings.Username?.Trim() ?? string.Empty;
        var fromEmail = string.IsNullOrWhiteSpace(_settings.FromEmail)
            ? username
            : _settings.FromEmail.Trim();
        var fromName = string.IsNullOrWhiteSpace(_settings.FromName)
            ? "MH Work"
            : _settings.FromName.Trim();
        var rawPassword = _settings.Password?.Trim() ?? string.Empty;
        var password = host.Contains("gmail.com", StringComparison.OrdinalIgnoreCase)
            ? rawPassword.Replace(" ", string.Empty, StringComparison.Ordinal)
            : rawPassword;
        var port = _settings.Port > 0 ? _settings.Port : 587;

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(fromEmail) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            var configError =
                "EmailSettings chưa được cấu hình đầy đủ (cần Host, Username, Password/AppPassword và FromEmail).";
            _logger.LogError(
                "Không thể gửi email '{Subject}' tới {Email}: {Reason}",
                subject,
                toEmail,
                configError);
            throw new InvalidOperationException(configError);
        }

        var message = new MimeMessage();

        message.From.Add(
            new MailboxAddress(
                fromName,
                fromEmail));

        message.To.Add(
            MailboxAddress.Parse(toEmail.Trim()));

        message.Subject = subject;

        message.Body = new BodyBuilder
        {
            HtmlBody = htmlBody
        }.ToMessageBody();

        using var smtp = new SmtpClient();

        var socketOptions = !_settings.EnableSsl
            ? SecureSocketOptions.None
            : port == 465
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

        try
        {
            await smtp.ConnectAsync(
                host,
                port,
                socketOptions,
                cancellationToken);

            await smtp.AuthenticateAsync(
                username,
                password,
                cancellationToken);

            await smtp.SendAsync(
                message,
                cancellationToken);

            await smtp.DisconnectAsync(
                true,
                cancellationToken);

            _logger.LogInformation(
                "Email '{Subject}' sent successfully to {Email}",
                subject,
                toEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send email '{Subject}' to {Email}",
                subject,
                toEmail);

            throw;
        }
    }

    public Task SendRegistrationEmailAsync(
        string email,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
        => SendEmailAsync(email, subject, body, cancellationToken);
}