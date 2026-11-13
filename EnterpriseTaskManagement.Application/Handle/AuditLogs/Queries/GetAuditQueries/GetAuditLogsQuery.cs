using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogs;

[AuthorizePermission(PermissionConstants.AuditLog.View)]
public sealed record GetAuditLogsQuery(
    string? Search = null,
    AuditModule? Module = null,
    AuditAction? Action = null,
    AuditEntityType? EntityType = null,
    Guid? UserId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? SortBy = "createdAt",
    bool SortDescending = true,
    int PageNumber = 1,
    int PageSize = 10)
    : IRequest<Result<PagedList<AuditLogListItemDto>>>;
