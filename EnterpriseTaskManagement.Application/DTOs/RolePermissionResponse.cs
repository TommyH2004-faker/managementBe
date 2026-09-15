namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record RolePermissionResponse(
    Guid Id,
    string Code,
    string Module,
    string Action,
    string DisplayName,
    string Description);