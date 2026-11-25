using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Permissions.GetPermissionById;

[AuthorizePermission(PermissionConstants.Permission.View)]
public sealed record GetPermissionByIdQuery(
    Guid Id)
    : IRequest<Result<PermissionResponse>>;