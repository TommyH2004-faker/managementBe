using EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardTasks;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.DeleteTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetAllTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetDetailTaskQueries;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

[ApiController]
[Route("api/v1")]
[Authorize]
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
    [HttpPut("tasks/{taskId:guid}")]
    public async Task<IActionResult> Update(
        Guid taskId,
        [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateTaskCommand(
            taskId,
            request.Title,
            request.Description,
            request.Priority,
            request.StartDate,
            request.DueDate);

        var result = await mediator.Send(
            command,
            cancellationToken);

        return HandleResult(result);
    }
    public sealed record UpdateTaskRequest(
        string Title,
        string Description,
        TaskPriority Priority,
        DateTime? StartDate,
        DateTime? DueDate
    );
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
    [HttpDelete("tasks/{taskId:guid}")]
    public async Task<IActionResult> DeleteTask(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var command = new DeleteTaskCommand(taskId);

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
    [HttpPut("tasks/{taskId:guid}/assignees")]
    public async Task<IActionResult> Assign(
        Guid taskId,
        [FromBody] AssignTaskRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AssignTaskCommand(
            taskId,
            request.EmployeeIds);

        var result = await mediator.Send(
            command,
            cancellationToken);

        return HandleResult(result);
    }
    [HttpGet("getalltasks")]
    public async Task<IActionResult> GetAllTasks(
        [FromQuery] int page,
        [FromQuery] int pageSize,
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] Guid? projectId,
        [FromQuery] Guid? assigneeId,
        [FromQuery] string sortBy = "CreatedAt",
        [FromQuery] string sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        var query = new GetAllTasksQuery(
            page,
            pageSize,
            search,
            status,
            projectId,
            assigneeId,
            sortBy,
            sortDirection);

        var result = await mediator.Send(
            query,
            cancellationToken);

        return HandleResult(result);
    }
}