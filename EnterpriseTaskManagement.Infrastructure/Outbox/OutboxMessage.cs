// Domain/Common/Outbox/OutboxMessage.cs
using EnterpriseTaskManagement.Domain.Common.Events;

namespace EnterpriseTaskManagement.Infrastructure.Outbox;
    
public class OutboxMessage
{
    public Guid Id { get; set; }
    public string AggregateId { get; set; }
    public string EventType { get; set; }
    public string EventData { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public int RetryCount { get; set; }
    public string? Error { get; set; }

    public OutboxMessage(
        Guid aggregateId,
        IDomainEvent domainEvent,
        string eventData)
    {
        Id = Guid.NewGuid();
        AggregateId = aggregateId.ToString();
        EventType = domainEvent.GetType().FullName;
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
    }
}