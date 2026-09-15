using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.Queries.GetRolePermission;

public sealed record GetRolePermissionsQuery(Guid RoleId)
    : IRequest<Result<IReadOnlyList<PermissionResponse>>>;