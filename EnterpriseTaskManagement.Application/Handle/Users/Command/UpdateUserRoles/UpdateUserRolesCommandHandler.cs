using EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserRoles;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Authorization.Users.Roles.Commands.UpdateUserRoles;

public sealed class UpdateUserRolesCommandHandler
    : IRequestHandler<UpdateUserRolesCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateUserRolesCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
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

        await _userRepository.UpdateAsync(
            user,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}