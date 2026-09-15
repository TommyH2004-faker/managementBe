namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record UserRolePermissionResponse(
    Guid RoleId,
    string RoleCode,
    string RoleDisplayName,
    string RoleDescription,
    IReadOnlyCollection<UserPermissionResponse> Permissions);