

using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogStatsQuery;

[AuthorizePermission(PermissionConstants.AuditLog.View)]
public sealed record GetAuditLogStatsQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null)
    : IRequest<Result<AuditLogStatsDto>>;
