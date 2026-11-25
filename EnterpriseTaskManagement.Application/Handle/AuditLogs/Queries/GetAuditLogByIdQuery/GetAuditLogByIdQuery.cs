
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogByIdQuery;

[AuthorizePermission(PermissionConstants.AuditLog.View)]
public sealed record GetAuditLogByIdQuery(Guid Id)
    : IRequest<Result<AuditLogDetailDto>>;
