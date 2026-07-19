using EnterpriseTaskManagement.Domain.Entities;

namespace EnterpriseTaskManagement.Domain.Background;

public class BackgroundJob : BaseEntity
{
	public string Name { get; set; } = string.Empty;
	public string Queue { get; set; } = "default";
	public string PayloadJson { get; set; } = "{}";
	public BackgroundJobStatus Status { get; set; } = BackgroundJobStatus.Pending;
	public int RetryCount { get; set; }
	public int MaxRetryCount { get; set; } = 3;
	public DateTimeOffset? ScheduledAtUtc { get; set; }
	public DateTimeOffset? StartedAtUtc { get; set; }
	public DateTimeOffset? FinishedAtUtc { get; set; }
	public string? LastError { get; set; }
}

