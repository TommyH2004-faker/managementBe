using EnterpriseTaskManagement.Application.Features.Chat;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.Communication;

[ApiController]
[Authorize]
[Route("api/v1/employees/search")]
public sealed class EmployeeSearchController : ControllerBase
{
    private readonly IMediator _mediator;
    public EmployeeSearchController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] string? search, [FromQuery] Guid? departmentId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new SearchEmployeesQuery(search, departmentId), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}
