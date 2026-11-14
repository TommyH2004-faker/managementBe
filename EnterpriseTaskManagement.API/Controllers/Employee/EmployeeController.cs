using EnterpriseTaskManagement.Application.Handle.Employee.Command.CreateEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.DeleteEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.UpdateEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetAllEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetPendingAccounts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("api/v1/employees")]
[ApiController]
[Authorize]
public sealed class EmployeeController : ApiController
{
    private readonly IMediator _mediator;

    public EmployeeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("pending-accounts")]
    public async Task<IActionResult> GetPendingAccounts(
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetPendingAccountsQuery(),
            cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetAllEmployeesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }
    [HttpPut("{employeeId:guid}")]
    public async Task<IActionResult> Update(
        Guid employeeId,
        [FromBody] UpdateEmployeeCommand command,
        CancellationToken cancellationToken)
    {
        command.EmployeeId = employeeId;

        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{employeeId:guid}")]
    public async Task<IActionResult> Delete(
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new DeleteEmployeeCommand(employeeId),
            cancellationToken);

        return HandleResult(result);
    }
}