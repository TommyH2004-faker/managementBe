
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogByIdQuery;
using EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogFiltersQuery;
using EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogs;
using EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogStatsQuery;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EnterpriseTaskManagement.API.Controllers.AuditLogController;
[ApiController]
[Route("api/v1/audit-logs")]
[Authorize(Policy = PermissionConstants.AuditLog.View)]
public sealed class AuditLogController : ApiController
{
    private readonly IMediator _mediator;

    public AuditLogController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] AuditModule? module,
        [FromQuery] AuditAction? action,
        [FromQuery] AuditEntityType? entityType,
        [FromQuery] Guid? userId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? sortBy = "createdAt",
        [FromQuery] bool sortDescending = true,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new GetAuditLogsQuery(
            search,
            module,
            action,
            entityType,
            userId,
            fromDate,
            toDate,
            sortBy,
            sortDescending,
            pageNumber,
            pageSize);

        var result = await _mediator.Send(query, cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var query = new GetAuditLogStatsQuery(fromDate, toDate);

        var result = await _mediator.Send(query, cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("filters")]
    public async Task<IActionResult> GetFilters(
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetAuditLogFiltersQuery(),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetAuditLogByIdQuery(id),
            cancellationToken);

        return HandleResult(result);
    }
}
