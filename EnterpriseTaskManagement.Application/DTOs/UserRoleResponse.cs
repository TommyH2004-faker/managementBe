namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record UserRoleResponse(
    Guid Id,
    string Code,
    string DisplayName,
    string Description);