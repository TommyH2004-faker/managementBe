
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;

namespace EnterpriseTaskManagement.Application.Features.Projects;

// ─── Project Summary (dùng trong list) ───────────────────────────────────────
public record ProjectSummary(
    Guid Id,
    string Code,
    string Name,
    string Description,
    Guid? DepartmentId,
    Guid? ManagerId,
    string DepartmentName,
    string ManagerName,
    DateTime? StartDate,
    DateTime? EndDate,
    string Priority,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    
    // Thêm 3 trường này vào cuối
    int MemberCount = 0,
    int TaskCount = 0,
    int Progress = 0,
    bool IsOverdue = false,
    int OverdueDays = 0,
    IReadOnlyList<string>? AllowedActions = null
);

// ─── Project Detail (GET /projects/{id}) ─────────────────────────────────────
public  class ProjectDetail
{
    public Guid Id { get; init; }
    public string Code { get; init; } = default!;
    public string Name { get; init; } = default!;
    public string Description { get; init; } = string.Empty;
    public Guid DepartmentId { get; init; }
    public Guid ManagerId { get; init; }
    public DateTime StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public string Priority { get; init; } = default!;
    public string Status { get; init; } = default!;
    public string? StatusReason { get; init; }
    public Guid? StatusChangedBy { get; init; }
    public DateTime? StatusChangedAt { get; init; }
    public bool IsOverdue { get; init; }
    public int OverdueDays { get; init; }
    public bool HasActivationRequest { get; init; }
    public bool HasInvalidManager { get; init; }
    public IReadOnlyList<string> AllowedActions { get; init; } = [];
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public string DepartmentName { get; init; } = default!;
    public string ManagerName { get; init; } = default!;
    public IReadOnlyList<ProjectMemberSummary> Members { get; init; } = [];
    public IReadOnlyList<MilestoneSummary> Milestones { get; init; } = [];
    public IReadOnlyList<BoardSummary> Boards { get; init; } = [];
}

public sealed record ProjectMemberSummary(
    Guid EmployeeId,
    string Role,
    DateTime JoinedDate,
    bool IsActive);

public sealed record MilestoneSummary(
    Guid Id,
    string Title,
    DateTime StartDate,
    DateTime DueDate,
    int Progress,
    string Status);

// ─── Paginated list ────────────────────────────────────────────────────────────
public sealed class ProjectPage
{
    public IReadOnlyList<ProjectSummary> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

// ─── Progress ─────────────────────────────────────────────────────────────────
public sealed class ProjectProgress
{
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = default!;
    public int OverallProgress { get; init; }
    public int TotalTasks { get; init; }
    public int CompletedTasks { get; init; }
    public int InProgressTasks { get; init; }
    public int ReviewTasks { get; init; }
    public int TodoTasks { get; init; }
    public int IncompleteTaskCount { get; init; }
    public bool HasIncompleteTasks => IncompleteTaskCount > 0;
    public int OverdueTaskCount { get; init; }
    public int TotalMilestones { get; init; }
    public int CompletedMilestones { get; init; }
    public IReadOnlyList<MilestoneProgress> MilestoneBreakdown { get; init; } = [];
}

public sealed record MilestoneProgress(
    Guid Id,
    string Title,
    int Progress,
    string Status,
    DateTime DueDate);

// ─── Statistics ───────────────────────────────────────────────────────────────
public sealed class ProjectStatistics
{
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = default!;
    public string Status { get; init; } = default!;
    public int TotalMembers { get; init; }
    public int ActiveMembers { get; init; }
    public int TotalMilestones { get; init; }
    public int CompletedMilestones { get; init; }
    public int TotalKanbanBoards { get; init; }
    public int TotalTasks { get; init; }
    public int CompletedTasks { get; init; }
    public DateTime CreatedDate { get; init; }
    public DateTime StartDate { get; init; }
    public DateTime? EndDate { get; init; }
}

// ─── Board Summary (GET /projects/{id}/boards) ───────────────────────────────
public sealed record BoardSummary(
    Guid Id,
    string Name,
    string Description,
    string BoardType,
    bool IsDefault,
    int ColumnCount,
    int TaskCount);

// ─── Board Detail (GET /projects/{id}/boards/{boardId}) ──────────────────────
public sealed class BoardDetail
{
    public Guid Id { get; init; }
    public Guid ProjectId { get; init; }
    public string Name { get; init; } = default!;
    public string Description { get; init; } = string.Empty;
    public string BoardType { get; init; } = default!;
    public bool IsDefault { get; init; }
    public IReadOnlyList<ColumnDetail> Columns { get; init; } = [];
}

public sealed class ColumnDetail
{
    public Guid Id { get; init; }
    public string Name { get; init; } = default!;
    public string ColumnType { get; init; } = default!;
    public int OrderIndex { get; init; }
    public int WipLimit { get; init; }
    public string Color { get; init; } = default!;
    public bool IsCompletedColumn { get; init; }
    public IReadOnlyList<TaskCard> Tasks { get; init; } = [];
}

// ─── Task Card (board view) ───────────────────────────────────────────────────


public sealed class TaskCard
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid BoardId { get; set; }

    public Guid ColumnId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string TaskType { get; set; } = string.Empty;

    public string Priority { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public int Position { get; set; }

    public uint Version { get; set; }

    public int Progress { get; set; }

    public int StoryPoint { get; set; }

    public decimal EstimateHour { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? DueDate { get; set; }

    public Guid ReporterId { get; set; }

    public string ReporterName { get; set; } = string.Empty;

    public bool IsArchived { get; set; }

    public DateTime CreatedAt { get; set; }

    public IReadOnlyList<TaskAssigneeCard> Assignees { get; set; }
        = [];

    public IReadOnlyList<TaskLabelCard> Labels { get; set; }
        = [];

    public int CommentCount { get; set; }

    public int AttachmentCount { get; set; }

    public bool IsOverdue => DueDate.HasValue && DateTime.UtcNow > DueDate.Value && !string.Equals(Status, "Done", StringComparison.OrdinalIgnoreCase);

    public int DaysOverdue => IsOverdue ? (int)Math.Ceiling((DateTime.UtcNow - DueDate!.Value).TotalDays) : 0;

    public IReadOnlyList<string> Warnings { get; set; } = [];
}
public sealed class TaskAssigneeCard
{
    public Guid Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public bool IsFormerMember { get; set; }

    public Guid AssignedBy { get; set; }

    public bool CanRemove { get; set; } = true;
}
public sealed class TaskLabelCard
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = "#0d6efd";
}