using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.Queries.GetRolePermission;

public sealed class GetRolePermissionsQueryHandler
    : IRequestHandler<
        GetRolePermissionsQuery,
        Result<IReadOnlyList<PermissionResponse>>>
{

    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;


    public GetRolePermissionsQueryHandler(
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<IReadOnlyList<PermissionResponse>>> Handle(
        GetRolePermissionsQuery request,
        CancellationToken cancellationToken)
    {
        var permissions =
            await _roleRepository.GetByRoleIdAsync(
                request.RoleId,
                cancellationToken);

        var response = permissions
            .Select(permission => new PermissionResponse(
                permission.Id,
                permission.Code.Value,
                permission.Module,
                permission.Action,
                permission.DisplayName,
                permission.Description))
            .ToList();

        return Result.Success<IReadOnlyList<PermissionResponse>>(
            response);
    }
}