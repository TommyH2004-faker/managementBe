using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserCommand;

public sealed class UpdateUserAccessCommandHandler
    : IRequestHandler<UpdateUserAccessCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IPermissionRepository _permissionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateUserAccessCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork,
        IPermissionRepository permissionRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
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

        var updateResult = user.Update(
            request.Username,
            request.Email,
            request.FullName,
            (UserStatus)request.Status);

        if (updateResult.IsFailure)
            return updateResult;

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

        // ==========================================
        // 6. Save
        // ==========================================

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}