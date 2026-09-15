using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRolePermisison;
public sealed record UpdateRolePermissionsCommand(
    Guid RoleId,
    IReadOnlyCollection<Guid> PermissionIds)
    : IRequest<Result>;