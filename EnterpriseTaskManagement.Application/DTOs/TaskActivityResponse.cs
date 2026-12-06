using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record TaskActivityResponse(
    Guid Id,
    Guid? EmployeeId,
    ActivityType ActivityType,
    Guid EntityId,
    string Title,
    string Description,
    Guid CorrelationId,
    DateTime CreatedAt,
    string? ActorName = null
);