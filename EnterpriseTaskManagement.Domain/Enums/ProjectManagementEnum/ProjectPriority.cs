using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

namespace EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;

public enum ProjectPriority
{
    Low = 1,

    Medium = 2,

    High = 3,

    Critical = 4
}
public class UpdateProjectRequest
{
    public string Name { get; set; } = default!;
    public string Description { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public ProjectPriority Priority { get; set; }
}
 
public class ProjectFilterRequest
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SearchText { get; set; }
    public ProjectStatus? Status { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? ManagerId { get; set; }
    public bool? IsActive { get; set; }
    public string SortBy { get; set; } = nameof(Project.CreatedAt);
    public string SortOrder { get; set; } = "desc";
}
 
public class ProjectStatisticsResponse
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = default!;
    public string Status { get; set; } = default!;
    public int TotalMembers { get; set; }
    public int ActiveMembers { get; set; }
    public int TotalMilestones { get; set; }
    public int CompletedMilestones { get; set; }
    public int TotalKanbanBoards { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}
 