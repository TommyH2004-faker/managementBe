using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;

namespace EnterpriseTaskManagement.Application.DTOs;
public class ProjectMemberResponse
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = default!;
    public string EmployeeEmail { get; set; } = default!;
    public string Role { get; set; } = default!;
    public DateTime JoinedDate { get; set; }
    public DateTime? LeftDate { get; set; }
    public bool IsActive { get; set; }
}
 
public class AddProjectMemberRequest
{
    public Guid EmployeeId { get; set; }
    public ProjectMemberRole Role { get; set; }
}
 
public class UpdateProjectMemberRoleRequest
{
    public ProjectMemberRole Role { get; set; }
}
 
public class ProjectMemberFilterRequest
{
    public Guid ProjectId { get; set; }
    public bool? IsActive { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}