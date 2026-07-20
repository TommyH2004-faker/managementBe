// Domain/Common/Outbox/OutboxMessage.cs
using EnterpriseTaskManagement.Domain.Common.Events;

namespace EnterpriseTaskManagement.Infrastructure.Outbox;
    
public class OutboxMessage
{
    public Guid Id { get; private set; }

    public string AggregateId { get; private set; } = default!;

    public string EventType { get; private set; } = default!;

    public string EventData { get; private set; } = default!;

    public DateTime CreatedAt { get; private set; }

    public DateTime? ProcessedAt { get; private set; }

    public int RetryCount { get; private set; }
    public DateTime? NextRetryAt { get; private set; }

    public string? CorrelationId { get; private set; }
    public string? Error { get; private set; }
    private OutboxMessage()
    {
    }
    public OutboxMessage(
        Guid aggregateId,
        IDomainEvent domainEvent,
        string eventData)
    {
        Id = Guid.NewGuid();

        AggregateId = aggregateId.ToString();

        EventType = domainEvent.GetType().FullName!;

        EventData = eventData;

        CreatedAt = DateTime.UtcNow;

        RetryCount = 0;
    }

    public bool IsProcessed => ProcessedAt.HasValue;

    public void MarkAsProcessed()
    {
        ProcessedAt = DateTime.UtcNow;
    }

    public void IncrementRetry(string error)
    {
        RetryCount++;
        Error = error;

        NextRetryAt = DateTime.UtcNow.AddMinutes(
            Math.Min(RetryCount * 5, 60));
    }
}