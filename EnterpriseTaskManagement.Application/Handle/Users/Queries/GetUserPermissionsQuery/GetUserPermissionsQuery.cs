
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserPermissionsQuery;
public sealed record GetUserPermissionsQuery(
    Guid UserId)
    : IRequest<Result<UserPermissionsResponse>>;