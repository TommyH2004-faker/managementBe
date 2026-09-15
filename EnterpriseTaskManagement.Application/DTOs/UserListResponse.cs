using EnterpriseTaskManagement.Application.DTOs;

namespace EnterpriseTaskManagement.Application.Identity.Users.Queries.GetUsers;

public sealed record UserListResponse(
    Guid Id,
    string Username,
    string Email,
    string FullName,
    int Status,
    IReadOnlyCollection<UserRoleResponse> Roles
);

