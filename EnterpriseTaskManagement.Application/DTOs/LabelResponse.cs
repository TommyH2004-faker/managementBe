namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record LabelResponse(
    Guid Id,
    Guid ProjectId,
    string Name,
    string Color,
    string Description,
    bool IsActive
);