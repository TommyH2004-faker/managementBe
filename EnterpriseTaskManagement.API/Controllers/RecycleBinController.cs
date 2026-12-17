using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Handle.RecycleBin.Command.HardDeleteProject;
using EnterpriseTaskManagement.Application.Handle.RecycleBin.Command.HardDeleteTask;
using EnterpriseTaskManagement.Application.Handle.RecycleBin.Command.RestoreProject;
using EnterpriseTaskManagement.Application.Handle.RecycleBin.Command.RestoreTask;
using EnterpriseTaskManagement.Application.Handle.RecycleBin.Queries.GetPagedRecycleBin;
using EnterpriseTaskManagement.Application.Handle.RecycleBin.Queries.GetRecycleBinItems;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[ApiController]
[Route("api/v1/recycle-bin")]
[Authorize]
public sealed class RecycleBinController(IMediator mediator) : ApiController
{
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Project.Restore)]
    public async Task<IActionResult> GetItems(CancellationToken cancellationToken)
    {
        var query = new GetRecycleBinItemsQuery();
        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionConstants.Project.Restore)]
    public async Task<IActionResult> GetPagedItems(
        [FromQuery] GetPagedRecycleBinQuery query,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("projects/{projectId:guid}/restore")]
    [Authorize(Policy = PermissionConstants.Project.Restore)]
    public async Task<IActionResult> RestoreProject(Guid projectId, CancellationToken cancellationToken)
    {
        var command = new RestoreProjectCommand(projectId);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("tasks/{taskId:guid}/restore")]
    [Authorize(Policy = PermissionConstants.Task.Delete)]
    public async Task<IActionResult> RestoreTask(Guid taskId, CancellationToken cancellationToken)
    {
        var command = new RestoreTaskCommand(taskId);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("projects/{projectId:guid}")]
    [Authorize(Policy = PermissionConstants.Project.Delete)]
    public async Task<IActionResult> HardDeleteProject(Guid projectId, CancellationToken cancellationToken)
    {
        var command = new HardDeleteProjectCommand(projectId);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("tasks/{taskId:guid}")]
    [Authorize(Policy = PermissionConstants.Task.Delete)]
    public async Task<IActionResult> HardDeleteTask(Guid taskId, CancellationToken cancellationToken)
    {
        var command = new HardDeleteTaskCommand(taskId);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
}
