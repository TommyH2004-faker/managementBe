using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserRoles;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Authorization.Users.Roles.Commands.UpdateUserRoles;

public sealed class UpdateUserRolesCommandHandler
    : IRequestHandler<UpdateUserRolesCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly ICurrentUser _currentUser;
    private readonly IUserSessionRepository _userSessionRepository;

    public UpdateUserRolesCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IUserSessionRepository userSessionRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _currentUser = currentUser;
        _userSessionRepository = userSessionRepository;
    }

    public async Task<Result> Handle(
        UpdateUserRolesCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
            return Result.Failure(UserErrors.NotFound);

        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
            return Result.Failure(CommonErrors.Forbidden);

        var actor = await _userRepository.GetByIdWithRolesAndPermissionsAsync(
            actorUserId,
            cancellationToken);
        if (actor is null ||
            actor.Status != Domain.Enums.IdentityEnum.UserStatus.Active ||
            !UserAccessRules.HasPermission(
                actor,
                PermissionConstants.Role.AssignToUser))
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        var actorIsSuperAdmin = UserAccessRules.IsSuperAdmin(actor);
        var targetIsSuperAdmin = UserAccessRules.IsSuperAdmin(user);
        if (targetIsSuperAdmin && !actorIsSuperAdmin)
            return Result.Failure(CommonErrors.Forbidden);

        var roleIds = request.RoleIds
            .Distinct()
            .ToHashSet();

        var roles = await _roleRepository.GetByIdsAsync(
            roleIds,
            cancellationToken);

        if (roles.Count != roleIds.Count)
            return Result.Failure(RoleErrors.NotFound);

        var currentRoleIds = user.UserRoles
            .Select(x => x.RoleId)
            .ToHashSet();
        var rolesChanged = !currentRoleIds.SetEquals(roleIds);
        if (!rolesChanged)
            return Result.Success();

        var currentlySuperAdmin = UserAccessRules.IsSuperAdmin(user);
        var remainsSuperAdmin = roles.Any(role =>
            string.Equals(
                role.Code.Value,
                "SUPER_ADMIN",
                StringComparison.OrdinalIgnoreCase));
        if ((currentlySuperAdmin || remainsSuperAdmin) && !actorIsSuperAdmin)
            return Result.Failure(CommonErrors.Forbidden);

        if (currentlySuperAdmin && !remainsSuperAdmin &&
            await _userRepository.CountActiveSuperAdminsAsync(
                user.Id,
                cancellationToken) == 0)
        {
            return Result.Failure(new Error(
                "User.LastSuperAdmin",
                "Không thể gỡ vai trò của SUPER_ADMIN cuối cùng.",
                ErrorType.Forbidden));
        }

        // Remove roles that are no longer selected
        foreach (var currentRoleId in currentRoleIds)
        {
            if (!roleIds.Contains(currentRoleId))
            {
                var result = user.RemoveRole(currentRoleId);

                if (result.IsFailure)
                    return result;
            }
        }

        // Add newly selected roles
        foreach (var role in roles)
        {
            if (!currentRoleIds.Contains(role.Id))
            {
                var result = user.AssignRole(role.Id);

                if (result.IsFailure)
                    return result;
            }
        }
        var addedRoleIds = roleIds.Except(currentRoleIds).ToList();
    var removedRoleIds = currentRoleIds.Except(roleIds).ToList();
    if (addedRoleIds.Count > 0 || removedRoleIds.Count > 0)
    {
        await _audit.RecordAsync(
            AuditModule.Security, AuditEntityType.UserRole, user.Id, AuditAction.AssignRole,
            $"Đổi vai trò của '{user.Username.Value}': +{addedRoleIds.Count} / -{removedRoleIds.Count}.",
            new { RoleIds = currentRoleIds },
            new { RoleIds = roleIds, Added = addedRoleIds, Removed = removedRoleIds },
            cancellationToken: cancellationToken);
    }
        await UserAccessRules.RevokeSessionsAsync(
            _userSessionRepository,
            user.Id,
            "Account security attributes changed",
            cancellationToken);

        await _userRepository.UpdateAsync(
            user,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}