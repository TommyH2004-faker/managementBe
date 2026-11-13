using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRole;

[AuthorizePermission(PermissionConstants.Role.Update)]
public record UpdateRoleCommand(
    Guid Id,
    string Code,
    string DisplayName,
    string Description
) : IRequest<Result>;
