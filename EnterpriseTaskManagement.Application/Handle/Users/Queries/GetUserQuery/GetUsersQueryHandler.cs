using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserQuery;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Identity.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandler
    : IRequestHandler<GetUsersQuery, Result<PagedList<UserListResponse>>>
{
    private readonly IUserRepository _userRepository;

    public GetUsersQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<PagedList<UserListResponse>>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken)
    {
        var users = await _userRepository.GetPagedAsync(
            request.PageNumber,
            request.PageSize,
            request.Search,
            request.SortBy,
            request.SortDescending,
            cancellationToken);

        var items = users.Items
            .Select(user => new UserListResponse(
                user.Id,
                user.Username.Value,
                user.Email.Value,
                user.FullName,
                (int)user.Status,
                user.UserRoles
                    .Where(userRole => userRole.Role is not null)
                    .Select(userRole => new UserRoleResponse(
                        userRole.Id,
                        userRole.Role!.Code.Value,
                        userRole.Role.DisplayName,
                        userRole.Role.Description))
                    .ToList()
            ))
            .ToList();

        var result = PagedList<UserListResponse>.Create(
            items,
            users.PageNumber,
            users.PageSize,
            users.TotalCount);

        return Result.Success(result);
    }
}