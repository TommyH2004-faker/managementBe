using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.GetMemberByProjectId;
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
    public string Name { get; set; }
    public string Email { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
}

