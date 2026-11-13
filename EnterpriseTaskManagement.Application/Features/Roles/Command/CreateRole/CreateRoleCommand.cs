using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.CreateRole;

[AuthorizePermission(PermissionConstants.Role.Create)]
public record CreateRoleCommand(string Code, string Name, string Description) : IRequest<Result<Guid>>;
