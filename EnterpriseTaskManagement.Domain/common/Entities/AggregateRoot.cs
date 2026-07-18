using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Events;
using EnterpriseTaskManagement.Domain.Common.Interfaces;

public abstract class AggregateRoot : AuditableEntity, IAggregateRoot
{
    public int Version { get; protected set; }

    protected void Raise(IDomainEvent domainEvent)
    {
        AddDomainEvent(domainEvent);
        Version++;
    }
}