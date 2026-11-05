
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record AuditLogListItemDto(
    Guid Id,
    Guid UserId,
    string? UserName,
    Guid? AffectedUserId,
    AuditModule Module,
    AuditEntityType EntityType,
    Guid EntityId,
    AuditAction Action,
    string Description,
    string? IpAddress,
    Guid? CorrelationId,
    DateTime CreatedAt);
