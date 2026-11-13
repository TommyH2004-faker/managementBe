using EnterpriseTaskManagement.Domain.Common.Interfaces;

namespace EnterpriseTaskManagement.Domain.Entities.Outbox;

public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public Guid Id { get; private set; }


    /// <summary>
    /// Aggregate sinh ra Integration Event.
    /// </summary>
    public Guid AggregateId { get; private set; }


    /// <summary>
    /// Integration Event type.
    /// </summary>
    public string EventType { get; private set; } = default!;


    /// <summary>
    /// Pending / Processing / Completed / Failed
    /// </summary>
    public string Status { get; private set; } = "Pending";


    /// <summary>
    /// Lock tránh nhiều worker xử lý cùng event.
    /// </summary>
    public DateTime? LockedUntil { get; private set; }


    /// <summary>
    /// Worker nào đang xử lý.
    /// </summary>
    public string? LockedBy { get; private set; }


    /// <summary>
    /// Json payload.
    /// </summary>
    public string EventData { get; private set; } = default!;


    /// <summary>
    /// Event tạo lúc nào.
    /// </summary>
    public DateTime OccurredOn { get; private set; }


    /// <summary>
    /// Xử lý thành công lúc nào.
    /// </summary>
    public DateTime? ProcessedOn { get; private set; }


    public int RetryCount { get; private set; }


    /// <summary>
    /// Retry lần tiếp theo.
    /// </summary>
    public DateTime? NextRetryAt { get; private set; }


    /// <summary>
    /// Trace request.
    /// </summary>
    public string? CorrelationId { get; private set; }


    public string? Error { get; private set; }



    public bool IsProcessed =>
        Status == "Completed";


    public bool IsDeadLetter =>
        Status == "DeadLetter";



    public OutboxMessage(
        Guid aggregateId,
        IIntegrationEvent integrationEvent,
        string eventData,
        string? correlationId = null)
    {
        Id = Guid.NewGuid();

        AggregateId = aggregateId;

        var type = integrationEvent.GetType();
        EventType = $"{type.FullName}, {type.Assembly.GetName().Name}";


        EventData = eventData;

        CorrelationId = correlationId;

        OccurredOn = DateTime.UtcNow;

        RetryCount = 0;

        Status = "Pending";
    }



    /// <summary>
    /// Worker claim event.
    /// </summary>
    public void MarkProcessing(
        string workerId,
        int lockSeconds = 60)
    {
        Status = "Processing";

        LockedBy = workerId;

        LockedUntil =
            DateTime.UtcNow.AddSeconds(lockSeconds);
    }



    /// <summary>
    /// Hoàn thành.
    /// </summary>
    public void MarkProcessed()
    {
        Status = "Completed";

        ProcessedOn =
            DateTime.UtcNow;


        LockedBy = null;

        LockedUntil = null;

        Error = null;

        NextRetryAt = null;
    }



    /// <summary>
    /// Thất bại + retry.
    /// </summary>
    public void MarkFailed(
        string error,
        int? maxRetry = null)
    {
        RetryCount++;

        Error = error;


        LockedBy = null;

        LockedUntil = null;


        if (maxRetry.HasValue && RetryCount >= maxRetry.Value)
        {
            Status = "DeadLetter";
            NextRetryAt = null;
            return;
        }


        Status = "Pending";


        // exponential backoff

        var delaySeconds =
            Math.Min(
                RetryCount * 5,
                300);


        NextRetryAt =
            DateTime.UtcNow
            .AddSeconds(delaySeconds);
    }



    /// <summary>
    /// Kiểm tra event còn xử lý được không.
    /// </summary>
    public bool CanProcess()
    {
        if(Status == "Completed"
            || Status == "DeadLetter")
            return false;


        if(Status == "Processing"
            && LockedUntil > DateTime.UtcNow)
            return false;


        if(NextRetryAt.HasValue
            && NextRetryAt > DateTime.UtcNow)
            return false;


        return true;
    }
}