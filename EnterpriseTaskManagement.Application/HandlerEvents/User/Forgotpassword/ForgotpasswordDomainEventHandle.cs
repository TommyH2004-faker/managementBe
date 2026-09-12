using EnterpriseTaskManagement.Application.IntegrationEvents.User;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Events.User;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.HandlerEvents.User.Forgotpassword;
public class ForgotpasswordDomainEventHandle : INotificationHandler<ForgotPasswordUserDomainEvent>
{
     private readonly IOutboxRepository _outboxRepository;
     public ForgotpasswordDomainEventHandle(IOutboxRepository outboxRepository)
     {
         _outboxRepository = outboxRepository;
     }
     public async Task Handle(ForgotPasswordUserDomainEvent notification, CancellationToken cancellationToken)
     {
         var integrationEvent = new ForgotPasswordIntegrationEvent(
             notification.UserId,
             notification.Email,
            notification.TemporaryPassword
         );

         await _outboxRepository.AddAsync(
             notification.UserId,
             integrationEvent,
             cancellationToken);
     }

   
}