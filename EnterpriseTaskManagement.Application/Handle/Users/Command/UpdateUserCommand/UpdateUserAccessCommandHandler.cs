using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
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

    public UpdateUserAccessCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork,
        IPermissionRepository permissionRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _permissionRepository = permissionRepository;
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

        // ==========================================
        // 1. Update User information
        // ==========================================
        var oldValues = new
        {
            Username = user.Username.Value, Email = user.Email.Value, user.FullName,
            Status = (int)user.Status, RoleIds = user.UserRoles.Select(x => x.RoleId).ToList()
        };
        var updateResult = user.Update(
            request.Username,
            request.Email,
            request.FullName,
            (UserStatus)request.Status);

        if (updateResult.IsFailure)
            return updateResult;

        if (user.EmployeeProfile is not null)
        {
            var syncEmpResult = user.EmployeeProfile.UpdateDetails(
                user.EmployeeProfile.EmployeeCode,
                user.FullName,
                user.Email.Value);

            if (syncEmpResult.IsFailure)
                return syncEmpResult;
        }

        // ==========================================
        // 2. Validate Roles
        // ==========================================

        var roles = await _roleRepository.GetByIdsAsync(
            request.RoleIds,
            cancellationToken);

        if (roles.Count != request.RoleIds.Count)
        {
            return Result.Failure(
                RoleErrors.NotFound);
        }

        // ==========================================
        // 3. Validate Permissions
        // ==========================================

        var permissionIds = request.RolePermissions
            .SelectMany(x => x.Value)
            .Distinct()
            .ToList();

        var permissions = await _permissionRepository.GetByIdsAsync(
            permissionIds,
            cancellationToken);

        if (permissions.Count != permissionIds.Count)
        {
            return Result.Failure(
                PermissionErrors.NotFound);
        }

        // ==========================================
        // 4. Update User Roles
        // ==========================================

        user.ClearRoles();

    foreach (var role in roles)
    {
        var assignResult = user.AssignRole(role.Id);

        if (assignResult.IsFailure)
            return assignResult;
    }
    await _audit.RecordAsync(
    AuditModule.Security, AuditEntityType.User, user.Id, AuditAction.Update,
    $"Cập nhật tài khoản '{user.Username.Value}' (thông tin, trạng thái, vai trò).",
    oldValues,
    new { request.Username, request.Email, request.FullName, request.Status, RoleIds = roles.Select(r => r.Id).ToList() },
    cancellationToken: cancellationToken);
        // ==========================================
        // 6. Save
        // ==========================================

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}