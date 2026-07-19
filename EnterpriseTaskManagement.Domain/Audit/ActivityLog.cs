using EnterpriseTaskManagement.Domain.Entities;

namespace EnterpriseTaskManagement.Domain.Audit;

public class ActivityLog : BaseEntity
{
	public Guid? UserId { get; set; }
	public Guid? ProjectId { get; set; }
	public Guid? TaskItemId { get; set; }
	public string Action { get; set; } = string.Empty;
	public string EntityName { get; set; } = string.Empty;
	public Guid? EntityId { get; set; }
	public string? Detail { get; set; }
	public string? MetadataJson { get; set; }
	public string? IpAddress { get; set; }
	public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;

	public User? User { get; set; }
	public Project? Project { get; set; }
	public TaskItem? TaskItem { get; set; }
}
