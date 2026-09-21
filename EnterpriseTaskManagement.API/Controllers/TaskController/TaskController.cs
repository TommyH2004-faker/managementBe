using EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardTasks;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetDetailTaskQueries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

[ApiController]
[Route("api/v1")]
public sealed class TaskController(IMediator mediator) : ApiController
{
    // ============================================================
    // CREATE TASK
    // POST /api/v1/projects/{projectId}/tasks
    // ============================================================

    [HttpPost("projects/{projectId:guid}/tasks")]
    public async Task<IActionResult> CreateTask(
        Guid projectId,
        [FromBody] CreateTaskCommand command,
        CancellationToken cancellationToken)
    {
        var request = command with
        {
            ProjectId = projectId
        };

        var result = await mediator.Send(
            request,
            cancellationToken);

        return HandleResult(result);
    }

    // ============================================================
    // MOVE TASK
    // PUT /api/v1/tasks/{taskId}/move
    // ============================================================

    [HttpPut("tasks/{taskId:guid}/move")]
    public async Task<IActionResult> MoveTask(
        Guid taskId,
        [FromBody] MoveTaskRequest request,
        CancellationToken cancellationToken)
    {
        var command = new MoveTaskCommand(
            taskId,
            request.ColumnId,
            request.Position);

        var result = await mediator.Send(
            command,
            cancellationToken);

        return HandleResult(result);
    }

    /// <summary>
    /// Body cho PUT /api/v1/tasks/{taskId}/move
    /// </summary>
    public sealed record MoveTaskRequest(
        Guid ColumnId,
        int Position);

    // ============================================================
    // GET TASKS IN BOARD
    // GET /api/v1/projects/{projectId}/boards/{boardId}/tasks
    // ============================================================

    [HttpGet("projects/{projectId:guid}/boards/{boardId:guid}/tasks")]
    public async Task<IActionResult> GetBoardTasks(
        Guid projectId,
        Guid boardId,
        CancellationToken cancellationToken)
    {
        var query = new BoardTasksQuery(
            projectId,
            boardId);

        var result = await mediator.Send(
            query,
            cancellationToken);

        return HandleResult(result);
    }

    // ============================================================
    // GET TASK DETAIL
    // GET /api/v1/tasks/{taskId}
    // ============================================================

    [HttpGet("tasks/{taskId:guid}")]
    public async Task<IActionResult> GetTaskDetail(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var query = new GetTaskDetailQuery(taskId);

        var result = await mediator.Send(
            query,
            cancellationToken);

        return HandleResult(result);
    }
}