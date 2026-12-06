using EnterpriseTaskManagement.Application.Handle.Tasks.Command.WorkLog.CreateWorkLog;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.WorkLog.DeleteWorkLog;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.WorkLog.GetTaskWorkLogs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

public sealed record CreateWorkLogRequest(DateTime StartTime, DateTime EndTime, string Description);

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class WorkLogsController(IMediator mediator) : ApiController
{
    [HttpPost("tasks/{taskId:guid}/worklogs")]
    public async Task<IActionResult> Create(
        Guid taskId,
        [FromBody] CreateWorkLogRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateWorkLogCommand(taskId, request.StartTime, request.EndTime, request.Description);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("tasks/{taskId:guid}/worklogs")]
    public async Task<IActionResult> GetByTaskId(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var query = new GetTaskWorkLogsQuery(taskId);
        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("worklogs/{workLogId:guid}")]
    public async Task<IActionResult> Delete(
        Guid workLogId,
        CancellationToken cancellationToken)
    {
        var command = new DeleteWorkLogCommand(workLogId);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
}
