using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserRoles;
public sealed record UpdateUserRolesCommand(
    Guid UserId,
    IReadOnlyCollection<Guid> RoleIds)
    : IRequest<Result>;