using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;

[AuthorizePermission(PermissionConstants.ProjectMember.Add)]
public sealed class AddProjectMemberCommand
    : IRequest<Result>
{
    public Guid ProjectId { get; init; }

    public Guid UserId { get; init; }

    public AddProjectMemberCommand(
        Guid projectId,
        Guid userId)
    {
        ProjectId = projectId;
        UserId = userId;
    }
}