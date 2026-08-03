namespace EnterpriseTaskManagement.Application.Abstractions.Email;

public interface IEmailService
{

    Task SendRegistrationEmailAsync(string email, string subject, string body, CancellationToken cancellationToken = default);
}
