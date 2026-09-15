namespace EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;

public sealed record PermissionResponse(
    Guid Id,
    string Code,
    string Module,
    string Action,
    string DisplayName,
    string Description);
