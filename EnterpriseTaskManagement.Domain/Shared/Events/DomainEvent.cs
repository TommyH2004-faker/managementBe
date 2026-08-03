using MediatR;

namespace EnterpriseTaskManagement.Domain.Common.Events;


public abstract class DomainEvent : IDomainEvent
{
    protected DomainEvent()
    {
        OccurredOn = DateTime.UtcNow;
    }


    public DateTime OccurredOn { get; }
}