
namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record AuditLogFiltersDto(
    IReadOnlyList<string> Modules,
    IReadOnlyList<string> Actions,
    IReadOnlyList<string> EntityTypes);
