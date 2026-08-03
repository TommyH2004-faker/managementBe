using EnterpriseTaskManagement.Application.IntergrationEvent.User;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Events.User;
using MediatR;

public class UserRegisteredDomainEventHandler
    : INotificationHandler<UserRegisterDomainEvent>
{
    private readonly IOutboxRepository _outboxRepository;

    public UserRegisteredDomainEventHandler(
        IOutboxRepository outboxRepository)
    {
        _outboxRepository = outboxRepository;
    }

    public async Task Handle(
        UserRegisterDomainEvent notification,
        CancellationToken cancellationToken)
    {
        var integrationEvent =
            new UserRegisteredIntegrationEvent(
                notification.UserId,
                notification.Email,
                notification.Username);

        await _outboxRepository.AddAsync(
        notification.UserId,
        integrationEvent,
        cancellationToken);
    }
}