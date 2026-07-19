using MediatR;

namespace EnterpriseTaskManagement.Domain.Common.Events;

public interface IDomainEvent : INotification
{

    DateTime OccurredOn { get; }
}