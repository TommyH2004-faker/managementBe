

using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogStatsQuery;
public sealed record GetAuditLogStatsQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null)
    : IRequest<Result<AuditLogStatsDto>>;
