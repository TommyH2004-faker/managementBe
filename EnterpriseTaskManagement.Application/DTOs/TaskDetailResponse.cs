using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Query.GetTaskDetail;

public sealed class TaskDetailResponse
{
    public Guid Id { get; init; }

    public Guid ProjectId { get; init; }

    public Guid BoardId { get; init; }

    public Guid ColumnId { get; init; }

    public Guid? ParentTaskId { get; init; }

    public Guid? MilestoneId { get; init; }

    public string Title { get; init; } = default!;

    public string Description { get; init; } = string.Empty;

    public TaskType TaskType { get; init; }

    public TaskPriority Priority { get; init; }

    public EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus Status { get; init; }

    public Guid ReporterId { get; init; }

    public string ReporterName { get; init; } = string.Empty;

    public int Position { get; init; }

    public int Progress { get; init; }

    public int StoryPoint { get; init; }

    public decimal EstimateHour { get; init; }

    public DateTime? StartDate { get; init; }

    public DateTime? DueDate { get; init; }

    public DateTime? CompletedDate { get; init; }

    public bool IsArchived { get; init; }

    public DateTime CreatedAt { get; init; }
    public List<Guid> AssigneeIds { get; init; } = new();
    public List<Guid> LabelIds { get; init; } = new();
}