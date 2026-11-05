
namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record AuditLogStatsDto(
    int Total,
    IReadOnlyDictionary<string, int> ByModule,
    IReadOnlyDictionary<string, int> ByAction);
