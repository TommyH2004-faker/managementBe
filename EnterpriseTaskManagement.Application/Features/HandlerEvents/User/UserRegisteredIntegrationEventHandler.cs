using EnterpriseTaskManagement.Application.Abstractions.Email;
using EnterpriseTaskManagement.Application.IntergrationEvent.User;
using MediatR;

public sealed class UserRegisteredIntegrationEventHandler
    : INotificationHandler<UserRegisteredIntegrationEvent>
{
    private readonly IEmailService _emailService;

    public UserRegisteredIntegrationEventHandler(
        IEmailService emailService)
    {
        _emailService = emailService;
    }

    public async Task Handle(
        UserRegisteredIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        await _emailService.SendRegistrationEmailAsync(
            notification.Email,
            "Welcome",
            $"Hello {notification.Username}, welcome to our platform!",
            cancellationToken);
    }
}