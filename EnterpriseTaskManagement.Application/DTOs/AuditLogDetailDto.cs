using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record AuditLogDetailDto(
    Guid Id,
    Guid UserId,
    string? UserName,
    Guid? AffectedUserId,
    string? AffectedUserName,
    AuditModule Module,
    AuditEntityType EntityType,
    Guid EntityId,
    AuditAction Action,
    string Description,
    string? OldValues,
    string? NewValues,
    string? IpAddress,
    string? UserAgent,
    Guid? CorrelationId,
    DateTime CreatedAt
);