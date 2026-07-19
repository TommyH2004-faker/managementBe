// Infrastructure/Events/DomainEventDispatcher.cs
using MediatR;
using EnterpriseTaskManagement.Domain.Common.Events;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.Events;

public class DomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IMediator _mediator;
    private readonly ILogger<DomainEventDispatcher> _logger;

    public DomainEventDispatcher(
        IMediator mediator,
        ILogger<DomainEventDispatcher> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task DispatchAsync(
        IEnumerable<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            try
            {
                _logger.LogInformation(
                    "Publishing domain event: {EventType}",
                    domainEvent.GetType().Name);

                // MediatR sẽ gọi tất cả INotificationHandler<T>
                await _mediator.Publish(domainEvent, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error publishing domain event: {EventType}",
                    domainEvent.GetType().Name);
                throw;
            }
        }
    }
}