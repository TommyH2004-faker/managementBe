using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.GetRoles;

[AuthorizePermission("ROLE.VIEW")]
public record GetRolesQuery() : IRequest<Result<IEnumerable<RoleResponse>>>;
