using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.Command.DeleteRole;

[AuthorizePermission(PermissionConstants.Role.Delete)]
public record DeleteRoleCommand(Guid RoleId) : IRequest<Result>;
