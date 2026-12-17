using System.Text;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardTasks;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.BulkImportTasks;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.DeleteTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.ReviewApproval.ApproveTaskReview;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.ReviewApproval.RejectTaskReview;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetAllTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetDetailTaskQueries;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

public sealed record ApproveReviewRequest(uint? Version = null);
public sealed record RejectReviewRequest(string Reason, uint? Version = null);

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
    [Authorize(Policy = PermissionConstants.Task.Create)]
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

        return HandleResult(result, warnings: result.IsSuccess ? result.Value.Warnings : null);
    }
    [HttpPut("tasks/{taskId:guid}")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Update(
        Guid taskId,
        [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        if (!request.Version.HasValue || request.Version.Value == 0)
        {
            return HandleResult(
                Domain.Common.Results.Result.Failure(
                    new Domain.Common.Results.Error(
                        "Task.VersionRequired",
                        "Thiếu thông tin phiên bản dữ liệu (version). Vui lòng tải lại công việc trước khi lưu.",
                        Domain.Enums.ErrorType.Validation)));
        }

        var command = new UpdateTaskCommand(
            taskId,
            request.Title,
            request.Description,
            request.Priority,
            request.StartDate,
            request.DueDate,
            request.Version);

        var result = await mediator.Send(
            command,
            cancellationToken);

        return HandleResult(result, warnings: result.IsSuccess ? result.Value.Warnings : null);
    }
    public sealed record UpdateTaskRequest(
        string Title,
        string Description,
        TaskPriority Priority,
        DateTime? StartDate,
        DateTime? DueDate,
        uint? Version = null
    );
        // ============================================================
        // MOVE TASK
        // PUT /api/v1/tasks/{taskId}/move
        // ============================================================

    [HttpPut("tasks/{taskId:guid}/move")]
    [Authorize(Policy = PermissionConstants.Task.Move)]
    public async Task<IActionResult> MoveTask(
        Guid taskId,
        [FromBody] MoveTaskRequest request,
        CancellationToken cancellationToken)
    {
        var command = new MoveTaskCommand(
            taskId,
            request.ColumnId,
            request.Position,
            Version: request.Version);

        var result = await mediator.Send(
            command,
            cancellationToken);

        return HandleResult(result);
    }
    [HttpDelete("tasks/{taskId:guid}")]
    [Authorize(Policy = PermissionConstants.Task.Delete)]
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
        int Position,
        uint? Version = null);

    // ============================================================
    // GET TASKS IN BOARD
    // GET /api/v1/projects/{projectId}/boards/{boardId}/tasks
    // ============================================================

    [HttpGet("projects/{projectId:guid}/boards/{boardId:guid}/tasks")]
    [Authorize(Policy = PermissionConstants.Project.ViewDetail)]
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
    [Authorize(Policy = PermissionConstants.Task.View)]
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
    [Authorize(Policy = PermissionConstants.Task.Assign)]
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
    [Authorize(Policy = PermissionConstants.Task.View)]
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

    // ============================================================
    // BULK IMPORT TASKS
    // ============================================================

    [HttpPost("projects/{projectId:guid}/tasks/import")]
    [Authorize(Policy = PermissionConstants.Task.Create)]
    public async Task<IActionResult> ImportTasks(
        Guid projectId,
        IFormFile file,
        [FromQuery] Guid? boardId,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return HandleResult(
                Domain.Common.Results.Result.Failure(
                    new Domain.Common.Results.Error(
                        "File.Empty",
                        "Vui lòng chọn tệp CSV hoặc Excel (.xlsx) hợp lệ.",
                        Domain.Enums.ErrorType.Validation)));
        }

        using var stream = file.OpenReadStream();
        var command = new BulkImportTasksCommand(projectId, stream, file.FileName, boardId);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result, warnings: result.IsSuccess ? result.Value.Warnings : null);
    }

    [HttpGet("projects/{projectId:guid}/tasks/import/template")]
    [Authorize(Policy = PermissionConstants.Task.Create)]
    public IActionResult DownloadTaskImportTemplate(Guid projectId)
    {
        var today = DateTime.UtcNow.Date;
        var s1 = today.AddDays(1).ToString("yyyy-MM-dd");
        var d1 = today.AddDays(5).ToString("yyyy-MM-dd");
        var s2 = today.AddDays(2).ToString("yyyy-MM-dd");
        var d2 = today.AddDays(7).ToString("yyyy-MM-dd");

        var csv = "Title,Description,Priority,StartDate,DueDate\r\n" +
                  $"Thiết kế giao diện người dùng,Mô tả chi tiết công việc,Medium,{s1},{d1}\r\n" +
                  $"Xây dựng API Backend,Viết REST API và validation,High,{s2},{d2}\r\n";
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "Mau_Import_CongViec.csv");
    }

    // ============================================================
    // REVIEW APPROVAL GATEWAY
    // ============================================================

    [HttpPost("tasks/{taskId:guid}/review/approve")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> ApproveReview(
        Guid taskId,
        [FromBody] ApproveReviewRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var command = new ApproveTaskReviewCommand(taskId, request?.Version);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("tasks/{taskId:guid}/review/reject")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> RejectReview(
        Guid taskId,
        [FromBody] RejectReviewRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RejectTaskReviewCommand(taskId, request?.Reason ?? string.Empty, request?.Version);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
}