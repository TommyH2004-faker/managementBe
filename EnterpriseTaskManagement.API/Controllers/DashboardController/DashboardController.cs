using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardSummary;
using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardWeeklyTrend;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("api/v1/dashboard")]
[Authorize]
public sealed class DashboardController : ApiController
{
    private readonly IMediator _mediator;

    public DashboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("summary")]
    [Authorize(Policy = PermissionConstants.Project.View)]
    public async Task<IActionResult> GetSummary(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetDashboardSummaryQuery(fromDate, toDate),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("weekly-trend")]
    [Authorize(Policy = PermissionConstants.Project.View)]
    public async Task<IActionResult> GetWeeklyTrend(
        [FromQuery] int? numberOfWeeks,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetDashboardWeeklyTrendQuery(numberOfWeeks ?? 4, fromDate, toDate),
            cancellationToken);

        return HandleResult(result);
    }
}