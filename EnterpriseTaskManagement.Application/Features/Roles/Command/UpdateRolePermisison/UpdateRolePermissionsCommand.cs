using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRolePermisison;

[AuthorizePermission(PermissionConstants.Role.AssignPermission)]
public sealed record UpdateRolePermissionsCommand(
    Guid RoleId,
    IReadOnlyCollection<Guid> PermissionIds)
    : IRequest<Result>;
