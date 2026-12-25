using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.GetMemberByProjectId;
[AuthorizePermission(PermissionConstants.ProjectMember.View)]
public class GetMemberByProjectIdQuery : IRequest<Result<List<MemberDto>>>
{
    public Guid ProjectId { get; set; }

    public GetMemberByProjectIdQuery(Guid projectId)
    {
        ProjectId = projectId;
    }

}

public class MemberDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid EmployeeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string ProjectRole { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public bool IsProjectManager { get; set; }
    public bool IsDepartmentManager { get; set; }
    public bool IsMandatoryMember => IsProjectManager || IsDepartmentManager;
}
