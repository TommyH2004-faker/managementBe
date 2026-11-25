

using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogFiltersQuery;

[AuthorizePermission(PermissionConstants.AuditLog.View)]
public sealed record GetAuditLogFiltersQuery
    : IRequest<Result<AuditLogFiltersDto>>;
