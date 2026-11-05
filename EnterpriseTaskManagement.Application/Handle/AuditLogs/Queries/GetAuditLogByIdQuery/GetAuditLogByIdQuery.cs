
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogByIdQuery;
public sealed record GetAuditLogByIdQuery(Guid Id)
    : IRequest<Result<AuditLogDetailDto>>;
