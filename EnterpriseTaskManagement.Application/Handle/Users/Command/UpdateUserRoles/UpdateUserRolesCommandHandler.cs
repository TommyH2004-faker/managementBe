using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserRoles;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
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
    public UpdateUserRolesCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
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
        await _userRepository.UpdateAsync(
            user,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}