

using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogFiltersQuery;
public sealed class GetAuditLogFiltersQueryHandler
    : IRequestHandler<
        GetAuditLogFiltersQuery,
        Result<AuditLogFiltersDto>>
{
    public Task<Result<AuditLogFiltersDto>> Handle(
        GetAuditLogFiltersQuery request,
        CancellationToken cancellationToken)
    {
        var dto = new AuditLogFiltersDto(
            Enum.GetNames<AuditModule>(),
            Enum.GetNames<AuditAction>(),
            Enum.GetNames<AuditEntityType>());

        return Task.FromResult(Result.Success(dto));
    }
}
