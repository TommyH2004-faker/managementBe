using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;

namespace EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

public sealed class ProjectStatusHistory : BaseEntity
{
    private ProjectStatusHistory()
    {
    }

    private ProjectStatusHistory(
        Guid projectId,
        ProjectStatus fromStatus,
        ProjectStatus toStatus,
        string? reason,
        Guid? changedBy,
        DateTime changedAt)
    {
        ProjectId = projectId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        Reason = reason;
        ChangedBy = changedBy;
        ChangedAt = changedAt;
    }

    public Guid ProjectId { get; private set; }
    public ProjectStatus FromStatus { get; private set; }
    public ProjectStatus ToStatus { get; private set; }
    public string? Reason { get; private set; }
    public Guid? ChangedBy { get; private set; }
    public DateTime ChangedAt { get; private set; }

    public static ProjectStatusHistory Create(
        Guid projectId,
        ProjectStatus fromStatus,
        ProjectStatus toStatus,
        string? reason,
        Guid? changedBy,
        DateTime changedAt)
        => new(projectId, fromStatus, toStatus, reason, changedBy, changedAt);
}
