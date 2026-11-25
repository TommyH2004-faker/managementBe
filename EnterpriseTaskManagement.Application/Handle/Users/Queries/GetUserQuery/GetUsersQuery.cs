using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Identity.Users.Queries.GetUsers;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserQuery;

[AuthorizePermission(PermissionConstants.User.View)]
public sealed record GetUsersQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    string? SortBy = null,
    bool SortDescending = false
) : IRequest<Result<PagedList<UserListResponse>>>;