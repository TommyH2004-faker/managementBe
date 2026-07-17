using EnterpriseTaskManagement.Domain.Common.Interfaces;

namespace EnterpriseTaskManagement.Domain.Common.Entities;


public abstract class AggregateRoot
    : AuditableEntity,
      IAggregateRoot
{
}