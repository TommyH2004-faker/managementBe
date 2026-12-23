namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record DepartmentResponse(
    Guid Id,
    string Code,
    string Name,
    bool IsActive,
    string? Description,
    Guid? ManagerUserId,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string? ManagerName = null,
    string? ManagerEmail = null,
    int MemberCount = 0,
    string? CurrentUserRole = null,
    bool CanCreateProject = false);
