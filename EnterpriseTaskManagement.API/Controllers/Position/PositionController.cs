using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Handle.Position.Command.ActivePosition;
using EnterpriseTaskManagement.Application.Handle.Position.Command.CreatePosition;
using EnterpriseTaskManagement.Application.Handle.Position.Command.DeactivePosition;
using EnterpriseTaskManagement.Application.Handle.Position.Command.DeletePosition;
using EnterpriseTaskManagement.Application.Handle.Position.Command.UpdatePosition;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.CheckPositionCodeExistQueries;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetAllPosition;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPagedPositions;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionByCode;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("api/v1/positions")]
[ApiController]
[Authorize]
public sealed class PositionController : ApiController
{
    private readonly IMediator _mediator;

    public PositionController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [Authorize(Policy = PermissionConstants.Position.View)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetAllPositionsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionConstants.Position.View)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] GetPagedPositionsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Position.View)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetPositionByIdQuery { Id = id },
            cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Position.Delete)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new DeletePositionCommand(id),
            cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("by-code/{code}")]
    [Authorize(Policy = PermissionConstants.Position.View)]
    public async Task<IActionResult> GetByCode(
        string code,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetPositionByCodeQuery { Code = code },
            cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("code-exists")]
    [Authorize(Policy = PermissionConstants.Position.View)]
    public async Task<IActionResult> CodeExists(
        [FromQuery] CheckPositionCodeExistsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [Authorize(Policy = PermissionConstants.Position.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreatePositionCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Position.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdatePositionCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.Id)
            return BadRequest("The route id does not match the command id.");

        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Position.Update)]
    public async Task<IActionResult> Activate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new ActivatePositionCommand { Id = id },
            cancellationToken);
        return HandleResult(result);
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = PermissionConstants.Position.Update)]
    public async Task<IActionResult> Deactivate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new DeactivatePositionCommand { Id = id },
            cancellationToken);
        return HandleResult(result);
    }
}