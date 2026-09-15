namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record UserRolesResponse(
    Guid UserId,
    IReadOnlyList<UserRoleResponse> Roles);
    