using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Permissions.GetPermissionById;
public sealed record GetPermissionByIdQuery(
    Guid Id)
    : IRequest<Result<PermissionResponse>>;