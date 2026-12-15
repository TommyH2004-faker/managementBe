using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Query.GetTaskDetail;

public sealed class TaskDetailResponse
{
    public Guid Id { get; init; }

    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
    public string ProjectCode { get; init; } = string.Empty;
    public string ProjectStatus { get; init; } = string.Empty;
    public DateTime? ProjectStartDate { get; init; }
    public DateTime? ProjectEndDate { get; init; }
    public bool CanAccessProject { get; init; }
    public Guid? ProjectManagerId { get; init; }
    public bool IsProjectManager { get; init; }
    public bool CanManageAssignees { get; init; }
    public bool CanManageSchedule { get; init; }
    public bool CanExecuteTask { get; init; }
    public bool CanMoveTask { get; init; }
    public bool CanComment { get; init; }
    public bool CanApproveReview { get; init; }
    public bool CanReopenTask { get; init; }
    public bool CanDeleteTask { get; init; }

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

    public uint Version { get; init; }

    public int Progress { get; init; }

    public int StoryPoint { get; init; }

    public decimal EstimateHour { get; init; }

    public DateTime? StartDate { get; init; }

    public DateTime? DueDate { get; init; }

    public DateTime? CompletedDate { get; init; }
    public bool IsOverdue { get; init; }
    public int DaysOverdue { get; init; }
    public bool IsCompletedLate { get; init; }
    public int DaysLate { get; init; }

    public bool IsArchived { get; init; }

    public DateTime CreatedAt { get; init; }
    public List<Guid> AssigneeIds { get; init; } = new();
    public List<TaskAssigneeCard> Assignees { get; init; } = new();
    public List<Guid> LabelIds { get; init; } = new();
}