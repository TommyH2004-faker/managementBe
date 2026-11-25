using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Authorization.Permissions.Queries.GetPermissions;

[AuthorizePermission(PermissionConstants.Permission.View)]
public sealed record GetPermissionsQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    string? SortBy = null,
    bool SortDescending = false)
    : IRequest<Result<PagedList<PermissionResponse>>>;