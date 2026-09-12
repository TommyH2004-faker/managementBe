using EnterpriseTaskManagement.Application.IntergrationEvent.Employee;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Events.Employee;
using MediatR;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Employee;

public sealed class EmployeeCreatedDomainEventHandler
    : INotificationHandler<EmployeeCreatedDomainEvent>
{
    private readonly IOutboxRepository _outboxRepository;

    public EmployeeCreatedDomainEventHandler(IOutboxRepository outboxRepository)
    {
        _outboxRepository = outboxRepository;
    }

    public Task Handle(
        EmployeeCreatedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        return _outboxRepository.AddAsync(
            notification.UserId,
            new EmployeeCreatedIntegrationEvent(
                notification.UserId,
                notification.EmployeeId,
                notification.EmployeeCode,
                notification.FullName,
                notification.Email,
                notification.Username,
                notification.TemporaryPassword,
                notification.DepartmentName,
                notification.PositionName),
            cancellationToken);
    }
}