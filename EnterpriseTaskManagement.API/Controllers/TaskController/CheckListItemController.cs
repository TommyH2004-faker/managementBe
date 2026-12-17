
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ChangeCheckListItemOrder;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CompleteCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CreateCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.DeleteCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ReopenCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.UpdateCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Queries.GetAllCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Queries.GetCheckListItemById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class ChecklistItemController : ApiController
{
    private readonly IMediator mediator;

    public ChecklistItemController(IMediator mediator)
    {
        this.mediator = mediator;
    }

    // =========================================================
    // GET /api/v1/checklists/{checklistId}/items
    // =========================================================

    [HttpGet("checklists/{checklistId:guid}/items")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetByChecklist(
        Guid checklistId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new GetChecklistItemsQuery(checklistId),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // GET /api/v1/checklist-items/{id}
    // =========================================================

    [HttpGet("checklist-items/{id:guid}")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new GetChecklistItemQuery(id),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // POST /api/v1/checklists/{checklistId}/items
    // =========================================================

    [HttpPost("checklists/{checklistId:guid}/items")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Create(
        Guid checklistId,
        [FromBody] CreateChecklistItemRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new CreateChecklistItemCommand(
                checklistId,
                request.Content,
                request.OrderIndex),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // PUT /api/v1/checklist-items/{id}
    // =========================================================

    [HttpPut("checklist-items/{id:guid}")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateChecklistItemRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new UpdateChecklistItemCommand(
                id,
                request.Content),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // DELETE /api/v1/checklist-items/{id}
    // =========================================================

    [HttpDelete("checklist-items/{id:guid}")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new DeleteChecklistItemCommand(id),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // PUT /api/v1/checklist-items/{id}/complete
    // =========================================================

    [HttpPut("checklist-items/{id:guid}/complete")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Complete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new CompleteChecklistItemCommand(id),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // PUT /api/v1/checklist-items/{id}/reopen
    // =========================================================

    [HttpPut("checklist-items/{id:guid}/reopen")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Reopen(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ReopenChecklistItemCommand(id),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // PUT /api/v1/checklist-items/{id}/order
    // =========================================================

    [HttpPut("checklist-items/{id:guid}/order")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> ChangeOrder(
        Guid id,
        [FromBody] ChangeChecklistItemOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ChangeChecklistItemOrderCommand(
                id,
                request.OrderIndex),
            cancellationToken);

        return HandleResult(result);
    }
}


public sealed record CreateChecklistItemRequest(
    string Content,
    int OrderIndex);

public sealed record UpdateChecklistItemRequest(
    string Content);

public sealed record ChangeChecklistItemOrderRequest(
    int OrderIndex);
