namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record RolePermissionPageResponse(
    Guid RoleId,
    string RoleCode,
    string RoleDisplayName,
    string RoleDescription,
    IReadOnlyList<RolePermissionResponse> Permissions);