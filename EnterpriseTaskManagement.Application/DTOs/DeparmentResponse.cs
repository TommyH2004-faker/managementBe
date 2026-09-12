namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record DepartmentResponse(
    Guid Id,
    string Code,
    string Name,
    bool IsActive,
    string? Description,
    Guid? ManagerUserId, 
    DateTime CreatedAt,
    DateTime? UpdatedAt);

    