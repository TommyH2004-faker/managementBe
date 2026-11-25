
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserPermissionsQuery;

[AuthorizePermission(PermissionConstants.User.View)]
public sealed record GetUserPermissionsQuery(
    Guid UserId)
    : IRequest<Result<UserPermissionsResponse>>;