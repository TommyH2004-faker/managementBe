using EnterpriseTaskManagement.Application.Handle.Tasks.ActivityTask.Queries.GetTaskActivities;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class TaskActivityController : ApiController
{
    private readonly IMediator _mediator;

    public TaskActivityController(
        IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("tasks/{taskId:guid}/activities")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetTaskActivities(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetTaskActivitiesQuery(taskId),
            cancellationToken);

        return HandleResult(result);
    }
}