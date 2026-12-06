using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.GetRoles;

public class GetRolesQueryHandler
    : IRequestHandler<GetRolesQuery, Result<PagedList<RoleResponse>>>
{
    private readonly IRoleRepository _roleRepository;

    public GetRolesQueryHandler(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public async Task<Result<PagedList<RoleResponse>>> Handle(
        GetRolesQuery request,
        CancellationToken cancellationToken)
    {
        var roles = await _roleRepository.GetAllAsync(cancellationToken);

        // Search
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();

            roles = roles.Where(role =>
                role.DisplayName.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase)
                || role.Code.Value.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase)
                || role.Description.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase));
        }

        // Sort
        roles = request.SortBy?.ToLowerInvariant() switch
        {
            "code" => request.SortDescending
                ? roles.OrderByDescending(x => x.Code.Value)
                : roles.OrderBy(x => x.Code.Value),

            "description" => request.SortDescending
                ? roles.OrderByDescending(x => x.Description)
                : roles.OrderBy(x => x.Description),

            _ => request.SortDescending
                ? roles.OrderByDescending(x => x.DisplayName)
                : roles.OrderBy(x => x.DisplayName)
        };

        var totalCount = roles.Count();

        // Pagination
        var pageNumber = request.PageNumber < 1
            ? 1
            : request.PageNumber;

        var pageSize = request.PageSize switch
        {
            <= 0 => 10,
            > 100 => 100,
            _ => request.PageSize
        };

        var pagedRoles = roles
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(role => new RoleResponse
            {
                Id = role.Id,
                Code = role.Code.Value,
                DisplayName = role.DisplayName,
                Description = role.Description,
                IsSystem = role.IsSystem,
                PermissionCount = role.RolePermissions.Count,
                UserCount = role.UserRoles.Count
            })
            .ToList();

        var result = PagedList<RoleResponse>.Create(
            pagedRoles,
            pageNumber,
            pageSize,
            totalCount);

        return Result.Success(result);
    }
}