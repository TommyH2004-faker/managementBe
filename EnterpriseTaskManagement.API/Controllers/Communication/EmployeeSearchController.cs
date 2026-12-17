using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.Communication;

[Authorize]
[Route("api/v1/employees/search")]
public sealed class EmployeeSearchController : ApiController
{
    private readonly IMediator _mediator;

    public EmployeeSearchController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [Authorize(Policy = PermissionConstants.Employee.View)]
    public async Task<IActionResult> Search(
        [FromQuery] string? search,
        [FromQuery] Guid? departmentId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new SearchEmployeesQuery(search, departmentId), cancellationToken);
        return HandleResult(result);
    }
}