using EnterpriseTaskManagement.Application.Repositories;
using MediatR;

namespace EnterpriseTaskManagement.Domain.Events.User.Active;
public class EmailRegistedDomainEventHandle : INotificationHandler<EmailVertificationCreateDomainEvent>
{
   private readonly IOutboxRepository _outboxRepository;

    public EmailRegistedDomainEventHandle(
        IOutboxRepository outboxRepository)
    {
        _outboxRepository = outboxRepository;
    }

    public async Task Handle(EmailVertificationCreateDomainEvent notification, CancellationToken cancellationToken)
    {
        var integrationEvent = new EmailRegistedIntergrationEvent(
            notification.UserId,
            notification.Email,
            notification.Username,
            notification.VerificationCode);

        await _outboxRepository.AddAsync(
            notification.UserId,
            integrationEvent,
            cancellationToken);
    }
}