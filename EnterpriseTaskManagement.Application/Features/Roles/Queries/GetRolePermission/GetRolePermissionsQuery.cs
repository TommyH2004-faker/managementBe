using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.Queries.GetRolePermission;

[AuthorizePermission(PermissionConstants.Role.View)]
public sealed record GetRolePermissionsQuery(Guid RoleId)
    : IRequest<Result<IReadOnlyList<PermissionResponse>>>;