namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record UserPermissionsResponse(
    Guid UserId,
    string Username,
    string Email,
    string FullName,
    int Status,
    IReadOnlyCollection<UserRolePermissionResponse> Roles);