using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;

public sealed class RemoveProjectMemberCommand
    : IRequest<Result>
{
    public Guid ProjectId { get; init; }

    public Guid UserId { get; init; }

    public RemoveProjectMemberCommand(
        Guid projectId,
        Guid userId)
    {
        ProjectId = projectId;
        UserId = userId;
    }
}