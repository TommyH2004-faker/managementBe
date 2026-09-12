namespace EnterpriseTaskManagement.Application.DTOs;
public class ProjectMilestoneResponse
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string Title { get; set; } = default!;
    public string Description { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public int Progress { get; set; }
    public string Status { get; set; } = default!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
 
public class CreateProjectMilestoneRequest
{
    public Guid ProjectId { get; set; }
    public string Title { get; set; } = default!;
    public string Description { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime DueDate { get; set; }
}
 
public class UpdateProjectMilestoneRequest
{
    public string Title { get; set; } = default!;
    public string Description { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime DueDate { get; set; }
}
 
public class UpdateMilestoneProgressRequest
{
    public int Progress { get; set; }
}
 
public class ProjectMilestoneFilterRequest
{
    public Guid ProjectId { get; set; }
    public string? SearchText { get; set; }
    public string? Status { get; set; }
    public bool? IsActive { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}