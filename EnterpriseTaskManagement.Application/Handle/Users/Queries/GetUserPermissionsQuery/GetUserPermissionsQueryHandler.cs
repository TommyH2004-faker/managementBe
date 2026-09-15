using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserPermissionsQuery;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Authorization.Users.Permissions.Queries.GetUserPermissions;

public sealed class GetUserPermissionsQueryHandler
    : IRequestHandler<
        GetUserPermissionsQuery,
        Result<UserPermissionsResponse>>
{
    private readonly IUserRepository _userRepository;

    public GetUserPermissionsQueryHandler(
        IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<UserPermissionsResponse>> Handle(
        GetUserPermissionsQuery request,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure<UserPermissionsResponse>(
                UserErrors.NotFound);
        }

        var roles = user.UserRoles
            .Where(userRole => userRole.Role is not null)
            .Select(userRole =>
            {
                var role = userRole.Role!;

                var permissions = role.RolePermissions
                    .Where(rolePermission =>
                        rolePermission.Permission is not null)
                    .Select(rolePermission =>
                    {
                        var permission = rolePermission.Permission!;

                        return new UserPermissionResponse(
                            permission.Id,
                            permission.Code.Value,
                            permission.Module,
                            permission.Action,
                            permission.DisplayName,
                            permission.Description);
                    })
                    .OrderBy(permission => permission.Module)
                    .ThenBy(permission => permission.Action)
                    .ToList();

                return new UserRolePermissionResponse(
                    role.Id,
                    role.Code.Value,
                    role.DisplayName,
                    role.Description,
                    permissions);
            })
            .ToList();

        return Result.Success(
            new UserPermissionsResponse(
                user.Id,
                user.Username.Value,
                user.Email.Value,
                user.FullName,
                (int)user.Status,
                roles));
    }
}