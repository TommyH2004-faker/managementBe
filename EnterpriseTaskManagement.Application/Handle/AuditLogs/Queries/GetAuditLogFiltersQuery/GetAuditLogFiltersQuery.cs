

using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogFiltersQuery;
public sealed record GetAuditLogFiltersQuery
    : IRequest<Result<AuditLogFiltersDto>>;
