using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.GetRoles;

[AuthorizePermission(PermissionConstants.Role.View)]
public record GetRolesQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    string? SortBy = "DisplayName",
    bool SortDescending = false
) : IRequest<Result<PagedList<RoleResponse>>>;