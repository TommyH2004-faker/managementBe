
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserRoleQueries;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Authorization.Users.Roles.Queries.GetUserRoles;

public sealed class GetUserRolesQueryHandler
    : IRequestHandler<
        GetUserRolesQuery,
        Result<UserRolesResponse>>
{
    private readonly IUserRepository _userRepository;

    public GetUserRolesQueryHandler(
        IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<UserRolesResponse>> Handle(
        GetUserRolesQuery request,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure<UserRolesResponse>(
                UserErrors.NotFound);
        }

        var roles = user.UserRoles
            .Select(x => x.Role)
            .Where(x => x is not null)
            .Select(x => new UserRoleResponse(
                x!.Id,
                x.Code.Value,
                x.DisplayName,
                x.Description))
            .ToList();

        return Result.Success(
            new UserRolesResponse(
                user.Id,
                roles));
    }
}