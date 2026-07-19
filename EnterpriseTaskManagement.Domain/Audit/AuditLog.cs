using EnterpriseTaskManagement.Domain.Entities;

namespace EnterpriseTaskManagement.Domain.Audit;

public class AuditLog : BaseEntity
{
	public Guid? UserId { get; set; }
	public string Action { get; set; } = string.Empty;
	public string EntityName { get; set; } = string.Empty;
	public Guid? EntityId { get; set; }
	public string? BeforeValueJson { get; set; }
	public string? AfterValueJson { get; set; }
	public string? IpAddress { get; set; }
	public string? UserAgent { get; set; }
	public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;

	public User? User { get; set; }
}
