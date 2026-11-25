using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Dependency.AddTaskDependency;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Dependency.RemoveTaskDependency;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Dependency.GetTaskDependencies;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

public sealed record AddDependencyRequest(Guid PredecessorTaskId, Guid SuccessorTaskId, DependencyType DependencyType);

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class TaskDependenciesController(IMediator mediator) : ApiController
{
    [HttpPost("tasks/dependencies")]
    public async Task<IActionResult> Add(
        [FromBody] AddDependencyRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AddTaskDependencyCommand(request.PredecessorTaskId, request.SuccessorTaskId, request.DependencyType);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result, warnings: result.IsSuccess ? result.Value.Warnings : null);
    }

    [HttpGet("tasks/{taskId:guid}/dependencies")]
    public async Task<IActionResult> GetByTaskId(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var query = new GetTaskDependenciesQuery(taskId);
        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("tasks/dependencies/{dependencyId:guid}")]
    public async Task<IActionResult> Remove(
        Guid dependencyId,
        CancellationToken cancellationToken)
    {
        var command = new RemoveTaskDependencyCommand(dependencyId);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
}
