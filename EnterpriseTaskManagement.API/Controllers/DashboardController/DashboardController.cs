using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardSummary;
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
    public async Task<IActionResult> GetSummary(
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetDashboardSummaryQuery(),
            cancellationToken);

        return HandleResult(result);
    }
}