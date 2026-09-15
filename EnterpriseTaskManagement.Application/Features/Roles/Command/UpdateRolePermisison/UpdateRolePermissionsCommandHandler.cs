
using EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRolePermisison;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Authorization.Roles.Permissions.Commands.UpdateRolePermissions;

public sealed class UpdateRolePermissionsCommandHandler
    : IRequestHandler<UpdateRolePermissionsCommand, Result>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IPermissionRepository _permissionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateRolePermissionsCommandHandler(
        IRoleRepository roleRepository,
        IPermissionRepository permissionRepository,
        IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _permissionRepository = permissionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateRolePermissionsCommand request,
        CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByIdAsync(
            request.RoleId,
            cancellationToken);

        if (role is null)
            return Result.Failure(RoleErrors.NotFound);

        var permissionIds = request.PermissionIds
            .Distinct()
            .ToHashSet();

        var permissions =
            await _permissionRepository.GetByIdsAsync(
                permissionIds,
                cancellationToken);

        if (permissions.Count != permissionIds.Count)
            return Result.Failure(PermissionErrors.NotFound);

        var currentPermissionIds = role.RolePermissions
            .Select(x => x.PermissionId)
            .ToHashSet();

        // Remove permissions không còn được chọn
        foreach (var currentPermissionId in currentPermissionIds)
        {
            if (!permissionIds.Contains(currentPermissionId))
            {
                var result = role.RemovePermission(
                    currentPermissionId);

                if (result.IsFailure)
                    return result;
            }
        }

        // Add permissions mới
        foreach (var permission in permissions)
        {
            if (!currentPermissionIds.Contains(permission.Id))
            {
                var result = role.AssignPermission(permission);

                if (result.IsFailure)
                    return result;
            }
        }

        await _roleRepository.UpdateAsync(
            role,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}