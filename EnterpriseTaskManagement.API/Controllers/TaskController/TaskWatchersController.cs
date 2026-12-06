using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Watcher.ToggleTaskWatcher;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Watcher.GetTaskWatchers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

public sealed record ToggleWatcherRequest(Guid? TargetUserId = null);

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class TaskWatchersController(IMediator mediator) : ApiController
{
    [HttpPost("tasks/{taskId:guid}/watchers/toggle")]
    public async Task<IActionResult> Toggle(
        Guid taskId,
        [FromBody] ToggleWatcherRequest? request,
        CancellationToken cancellationToken)
    {
        var command = new ToggleTaskWatcherCommand(taskId, request?.TargetUserId);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("tasks/{taskId:guid}/watchers")]
    public async Task<IActionResult> GetByTaskId(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var query = new GetTaskWatchersQuery(taskId);
        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }
}
