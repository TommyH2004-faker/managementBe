
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserRoleQueries;

[AuthorizePermission(PermissionConstants.User.View)]
public sealed record GetUserRolesQuery(
    Guid UserId)
    : IRequest<Result<UserRolesResponse>>;