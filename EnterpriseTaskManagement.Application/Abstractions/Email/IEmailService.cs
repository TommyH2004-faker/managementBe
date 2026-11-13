namespace EnterpriseTaskManagement.Application.Abstractions.Email;

public interface IEmailService
{
    Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default);

    Task SendRegistrationEmailAsync(
        string email,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
        => SendEmailAsync(email, subject, body, cancellationToken);
}
