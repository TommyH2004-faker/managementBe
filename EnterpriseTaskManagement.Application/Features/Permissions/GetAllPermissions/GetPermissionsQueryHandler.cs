using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Authorization.Permissions.Queries.GetPermissions;

public sealed class GetPermissionsQueryHandler
    : IRequestHandler<
        GetPermissionsQuery,
        Result<PagedList<PermissionResponse>>>
{
    private readonly IPermissionRepository _permissionRepository;

    public GetPermissionsQueryHandler(
        IPermissionRepository permissionRepository)
    {
        _permissionRepository = permissionRepository;
    }

    public async Task<Result<PagedList<PermissionResponse>>> Handle(
        GetPermissionsQuery request,
        CancellationToken cancellationToken)
    {
        var permissions =
            await _permissionRepository.GetPagedAsync(
                request.PageNumber,
                request.PageSize,
                request.Search,
                request.SortBy,
                request.SortDescending,
                cancellationToken);

        var items = permissions.Items
            .Select(permission => new PermissionResponse(
                permission.Id,
                permission.Code.Value,
                permission.Module,
                permission.Action,
                permission.DisplayName,
                permission.Description))
            .ToList();

        var response = PagedList<PermissionResponse>.Create(
            items,
            permissions.PageNumber,
            permissions.PageSize,
            permissions.TotalCount);

        return Result.Success(response);
    }
}