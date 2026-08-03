using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.GetRoles;

[AuthorizePermission(PermissionConstants.Role.View)]
public record GetRolesQuery() : IRequest<Result<IEnumerable<RoleResponse>>>;
