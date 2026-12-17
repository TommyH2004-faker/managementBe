using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CompleteCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CreateCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.DeleteCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.ReopenCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.UpdateCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Queries.GetCheckList;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class ChecklistController : ApiController
{
    private readonly IMediator mediator ;

    public ChecklistController(IMediator mediator)
    {
        this.mediator = mediator;
    }

    // =========================================================
    // GET /api/v1/tasks/{taskId}/checklists
    // =========================================================

    [HttpGet("tasks/{taskId:guid}/checklists")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetByTask(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new GetTaskChecklistsQuery(taskId),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // GET /api/v1/checklists/{id}
    // =========================================================

    [HttpGet("checklists/{id:guid}")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new GetChecklistQuery(id),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // POST /api/v1/tasks/{taskId}/checklists
    // =========================================================

    [HttpPost("tasks/{taskId:guid}/checklists")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Create(
        Guid taskId,
        [FromBody] CreateChecklistRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new CreateChecklistCommand(
                taskId,
                request.Title),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // PUT /api/v1/checklists/{id}
    // =========================================================

    [HttpPut("checklists/{id:guid}")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateChecklistRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new UpdateChecklistCommand(
                id,
                request.Title),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // DELETE /api/v1/checklists/{id}
    // =========================================================

    [HttpDelete("checklists/{id:guid}")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new DeleteChecklistCommand(id),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // PUT /api/v1/checklists/{id}/complete
    // =========================================================

    [HttpPut("checklists/{id:guid}/complete")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Complete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new CompleteChecklistCommand(id),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // PUT /api/v1/checklists/{id}/reopen
    // =========================================================

    [HttpPut("checklists/{id:guid}/reopen")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Reopen(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ReopenChecklistCommand(id),
            cancellationToken);

        return HandleResult(result);
    }
}

public sealed record CreateChecklistRequest(
    string Title);

public sealed record UpdateChecklistRequest(
    string Title);