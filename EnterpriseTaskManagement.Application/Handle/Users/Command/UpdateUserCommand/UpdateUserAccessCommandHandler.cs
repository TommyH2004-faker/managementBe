using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserCommand;

public sealed class UpdateUserAccessCommandHandler
    : IRequestHandler<UpdateUserAccessCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IAuditTrail _audit;
    private readonly IPermissionRepository _permissionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmployeeProfileRepository? _employeeRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUserSessionRepository _userSessionRepository;

    public UpdateUserAccessCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork,
        IPermissionRepository permissionRepository,
        IEmployeeProfileRepository? employeeRepository,
        ICurrentUser currentUser,
        IUserSessionRepository userSessionRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _permissionRepository = permissionRepository;
        _employeeRepository = employeeRepository;
        _currentUser = currentUser;
        _userSessionRepository = userSessionRepository;
    }

    public async Task<Result> Handle(
        UpdateUserAccessCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        var actor = await _userRepository.GetByIdWithRolesAndPermissionsAsync(
            actorUserId,
            cancellationToken);
        if (actor is null ||
            actor.Status != UserStatus.Active ||
            !UserAccessRules.HasPermission(actor, PermissionConstants.User.Update))
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        var actorIsSuperAdmin = UserAccessRules.IsSuperAdmin(actor);
        var targetIsSuperAdmin = UserAccessRules.IsSuperAdmin(user);
        if (targetIsSuperAdmin && !actorIsSuperAdmin)
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        var usernameCheck = Username.Create(request.Username);
        if (usernameCheck.IsFailure)
            return Result.Failure(usernameCheck.Error);

        var emailCheck = Email.Create(request.Email);
        if (emailCheck.IsFailure)
            return Result.Failure(emailCheck.Error);

        var normalizedUsername = usernameCheck.Value!.Value;
        var normalizedEmail = emailCheck.Value!.Value;

        if (await _userRepository.ExistsByUsernameAsync(normalizedUsername, excludeUserId: user.Id, cancellationToken: cancellationToken))
        {
            return Result.Failure(new Error(
                "User.UsernameExists",
                "Tên đăng nhập này đã được tài khoản khác sử dụng.",
                ErrorType.Conflict));
        }

        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, excludeUserId: user.Id, cancellationToken: cancellationToken))
        {
            return Result.Failure(new Error(
                "User.EmailExists",
                "Địa chỉ email này đã được tài khoản khác sử dụng.",
                ErrorType.Conflict));
        }

        if (_employeeRepository is not null)
        {
            var excludeEmpId = user.EmployeeProfile?.Id ?? Guid.Empty;
            var emailTakenByOtherEmployee = excludeEmpId != Guid.Empty
                ? await _employeeRepository.ExistsByEmailAsync(normalizedEmail, excludeEmpId, cancellationToken)
                : await _employeeRepository.ExistsByEmailAsync(normalizedEmail, cancellationToken);

            if (emailTakenByOtherEmployee)
            {
                return Result.Failure(EmployeeErrors.EmailAlreadyExists);
            }
        }

        var emailChanged = !string.Equals(
            user.Email.Value,
            normalizedEmail,
            StringComparison.OrdinalIgnoreCase);
        if (emailChanged &&
            !await _userRepository.HasVerifiedEmailAsync(
                user.Id,
                normalizedEmail,
                cancellationToken))
        {
            return Result.Failure(new Error(
                "User.EmailNotVerified",
                "Không thể đổi địa chỉ email sang địa chỉ chưa được xác minh.",
                ErrorType.Forbidden));
        }

        var requestedStatus = (UserStatus)request.Status;
        var statusChanged = user.Status != requestedStatus;

        var roles = await _roleRepository.GetByIdsAsync(
            request.RoleIds,
            cancellationToken);

        if (roles.Count != request.RoleIds.Count)
        {
            return Result.Failure(RoleErrors.NotFound);
        }

        var permissionIds = request.RolePermissions
            .SelectMany(rolePermissions => rolePermissions.Value)
            .Distinct()
            .ToList();

        var permissions = await _permissionRepository.GetByIdsAsync(
            permissionIds,
            cancellationToken);

        if (permissions.Count != permissionIds.Count)
        {
            return Result.Failure(PermissionErrors.NotFound);
        }

        var currentRoleIds = user.UserRoles
            .Select(userRole => userRole.RoleId)
            .ToHashSet();
        var requestedRoleIds = request.RoleIds.ToHashSet();
        var rolesChanged = !currentRoleIds.SetEquals(requestedRoleIds);
        var currentlySuperAdmin = UserAccessRules.IsSuperAdmin(user);
        var remainsSuperAdmin = roles.Any(role =>
            string.Equals(
                role.Code.Value,
                "SUPER_ADMIN",
                StringComparison.OrdinalIgnoreCase));

        if (rolesChanged &&
            !UserAccessRules.HasPermission(
                actor,
                PermissionConstants.Role.AssignToUser))
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        if ((remainsSuperAdmin || currentlySuperAdmin && !remainsSuperAdmin) &&
            !actorIsSuperAdmin)
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        var deactivatesSuperAdmin = currentlySuperAdmin &&
            user.Status == UserStatus.Active &&
            requestedStatus != UserStatus.Active;
        var removesSuperAdminRole = currentlySuperAdmin && !remainsSuperAdmin;
        if ((deactivatesSuperAdmin || removesSuperAdminRole) &&
            await _userRepository.CountActiveSuperAdminsAsync(
                user.Id,
                cancellationToken) == 0)
        {
            return Result.Failure(new Error(
                "User.LastSuperAdmin",
                "Không thể khóa hoặc gỡ vai trò của SUPER_ADMIN cuối cùng.",
                ErrorType.Forbidden));
        }

        // ==========================================
        // 1. Update User information
        // ==========================================
        var oldValues = new
        {
            Username = user.Username.Value, Email = user.Email.Value, user.FullName,
            Status = (int)user.Status, RoleIds = user.UserRoles.Select(x => x.RoleId).ToList()
        };
        var updateResult = user.Update(
            normalizedUsername,
            normalizedEmail,
            request.FullName,
            requestedStatus);

        if (updateResult.IsFailure)
            return updateResult;

        if (emailChanged)
        {
            user.IsEmailVerified = true;
            user.EmailVerifiedAt = DateTime.UtcNow;
        }

        if (user.EmployeeProfile is not null)
        {
            var syncEmpResult = user.EmployeeProfile.UpdateDetails(
                user.EmployeeProfile.EmployeeCode,
                user.FullName,
                user.Email.Value);

            if (syncEmpResult.IsFailure)
                return syncEmpResult;

            user.EmployeeProfile.SetActive(requestedStatus == UserStatus.Active && !user.IsDeleted);
        }

        if (rolesChanged)
        {
            user.ClearRoles();

            foreach (var role in roles)
            {
                var assignResult = user.AssignRole(role.Id);

                if (assignResult.IsFailure)
                    return assignResult;
            }
        }

        await _audit.RecordAsync(
            AuditModule.Security,
            AuditEntityType.User,
            user.Id,
            AuditAction.Update,
            $"Cập nhật tài khoản '{user.Username.Value}' (thông tin, trạng thái, vai trò).",
            oldValues,
            new
            {
                request.Username,
                request.Email,
                request.FullName,
                request.Status,
                RoleIds = roles.Select(role => role.Id).ToList()
            },
            cancellationToken: cancellationToken);

        if (rolesChanged || statusChanged || emailChanged)
        {
            await UserAccessRules.RevokeSessionsAsync(
                _userSessionRepository,
                user.Id,
                "Account security attributes changed",
                cancellationToken);
        }

        // ==========================================
        // 6. Save
        // ==========================================

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}