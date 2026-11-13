using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserRoles;

[AuthorizePermission(PermissionConstants.Role.AssignToUser)]
public sealed record UpdateUserRolesCommand(
    Guid UserId,
    IReadOnlyCollection<Guid> RoleIds)
    : IRequest<Result>;