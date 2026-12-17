
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.AssignTaskLabelCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.CreateLabelCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.DeleteLabelCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.RemoveTaskLabelCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.UpdateLabelCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Queries.GetTaskLabelsQuery;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Queries.GetProjectLabels;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class LabelController : ApiController
{
    private readonly IMediator _mediator;

    public LabelController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // =========================================================
    // PROJECT LABELS
    // =========================================================

    [HttpGet("projects/{projectId:guid}/labels")]
    [Authorize(Policy = PermissionConstants.Project.ViewDetail)]
    public async Task<IActionResult> GetProjectLabels(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetProjectLabelsQuery(projectId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("projects/{projectId:guid}/labels")]
    [Authorize(Policy = PermissionConstants.Project.Update)]
    public async Task<IActionResult> CreateLabel(
        Guid projectId,
        [FromBody] CreateLabelRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new CreateLabelCommand(
                projectId,
                request.Name,
                request.Color,
                request.Description),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPut("labels/{id:guid}")]
    [Authorize(Policy = PermissionConstants.Project.Update)]
    public async Task<IActionResult> UpdateLabel(
        Guid id,
        [FromBody] UpdateLabelRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new UpdateLabelCommand(
                id,
                request.Name,
                request.Color,
                request.Description),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpDelete("labels/{id:guid}")]
    [Authorize(Policy = PermissionConstants.Project.Update)]
    public async Task<IActionResult> DeleteLabel(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new DeleteLabelCommand(id),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // TASK LABELS
    // =========================================================

    [HttpGet("tasks/{taskId:guid}/labels")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetTaskLabels(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetTaskLabelsQuery(taskId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("tasks/{taskId:guid}/labels")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> AssignTaskLabel(
        Guid taskId,
        [FromBody] AssignTaskLabelRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new AssignTaskLabelCommand(
                taskId,
                request.LabelId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpDelete("tasks/{taskId:guid}/labels/{labelId:guid}")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> RemoveTaskLabel(
        Guid taskId,
        Guid labelId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new RemoveTaskLabelCommand(
                taskId,
                labelId),
            cancellationToken);

        return HandleResult(result);
    }
    public class UpdateLabelRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
    public class AssignTaskLabelRequest
    {
        public Guid LabelId { get; set; }
    }
    public class CreateLabelRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}