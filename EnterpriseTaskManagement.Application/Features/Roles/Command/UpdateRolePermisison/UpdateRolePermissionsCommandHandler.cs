
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRolePermisison;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Authorization.Roles.Permissions.Commands.UpdateRolePermissions;

public sealed class UpdateRolePermissionsCommandHandler
    : IRequestHandler<UpdateRolePermissionsCommand, Result>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IAuditTrail _audit;
    private readonly IPermissionRepository _permissionRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateRolePermissionsCommandHandler(
        IRoleRepository roleRepository,
        IPermissionRepository permissionRepository,
        IAuditTrail audit,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _permissionRepository = permissionRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _audit = audit;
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

        if (role.IsSystem)
            return Result.Failure(RoleErrors.CannotModifySystemRolePermissions);

        var permissionIds = request.PermissionIds
            .Distinct()
            .ToHashSet();

        var permissions =
            await _permissionRepository.GetByIdsAsync(
                permissionIds,
                cancellationToken);

        if (permissions.Count != permissionIds.Count)
            return Result.Failure(PermissionErrors.NotFound);

        var isSuperAdmin = _currentUser.Roles.Any(r =>
            string.Equals(r, "SUPER_ADMIN", StringComparison.OrdinalIgnoreCase));

        if (!isSuperAdmin && permissionIds.Count > 0)
        {
            var callerAllowedPermissionIds = new HashSet<Guid>();
            foreach (var roleCode in _currentUser.Roles)
            {
                var callerRole = await _roleRepository.GetByCodeAsync(roleCode, cancellationToken);
                if (callerRole is null) continue;
                foreach (var rp in callerRole.RolePermissions)
                {
                    callerAllowedPermissionIds.Add(rp.PermissionId);
                }
            }

            if (permissionIds.Any(pid => !callerAllowedPermissionIds.Contains(pid)))
                return Result.Failure(RoleErrors.CannotGrantExceedingPermissions);
        }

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
        var removedIds = currentPermissionIds.Except(permissionIds).ToList();
        var addedIds = permissionIds.Except(currentPermissionIds).ToList();
        if (addedIds.Count > 0 || removedIds.Count > 0)
        {
            await _audit.RecordAsync(
                AuditModule.Security, AuditEntityType.RolePermission, role.Id, AuditAction.Update,
                $"Cập nhật quyền của role '{role.DisplayName}': +{addedIds.Count} / -{removedIds.Count}.",
                new { Permissions = currentPermissionIds },
                new
                {
                    Permissions = permissionIds,
                    Added = permissions.Where(p => addedIds.Contains(p.Id)).Select(p => p.Code.Value).ToList(),
                    Removed = removedIds
                },
                cancellationToken: cancellationToken);
        }
        await _roleRepository.UpdateAsync(
            role,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}