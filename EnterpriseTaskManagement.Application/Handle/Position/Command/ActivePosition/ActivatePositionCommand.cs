using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.ActivePosition;

[AuthorizePermission(PermissionConstants.Position.Update)]
public class ActivatePositionCommand : IRequest<Result>
{
    public Guid Id { get; set; }
}
