using EnterpriseTaskManagement.Application.Handle.Tasks.Command.RemindCalendarTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarAiSummary;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarSummary;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarTasks;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarWorkload;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetUnscheduledTasks;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DomainTaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.API.Controllers;

public sealed record RemindCalendarTaskRequest(
    string? TargetScope = "project",
    string? CustomMessage = null);

[ApiController]
[Route("api/v1/calendar")]
[Authorize]
public sealed class CalendarController(IMediator mediator) : ApiController
{
    [HttpGet("tasks")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetCalendarTasks(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] string? scope = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? assigneeId = null,
        [FromQuery] DomainTaskStatus? status = null,
        [FromQuery] TaskPriority? priority = null,
        [FromQuery] bool? onlyMine = null,
        [FromQuery] bool includeCreatedByMe = false,
        [FromQuery] bool unassignedOnly = false,
        [FromQuery] bool overdueOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = new GetCalendarTasksQuery(
            startDate,
            endDate,
            scope,
            projectId,
            assigneeId,
            status,
            priority,
            onlyMine,
            includeCreatedByMe,
            unassignedOnly,
            overdueOnly);

        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("unscheduled")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetUnscheduledTasks(
        [FromQuery] string? scope = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? assigneeId = null,
        [FromQuery] DomainTaskStatus? status = null,
        [FromQuery] TaskPriority? priority = null,
        [FromQuery] bool? onlyMine = null,
        [FromQuery] bool includeCreatedByMe = false,
        [FromQuery] bool unassignedOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = new GetCalendarUnscheduledTasksQuery(
            scope,
            projectId,
            assigneeId,
            status,
            priority,
            onlyMine,
            includeCreatedByMe,
            unassignedOnly);

        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("summary")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetCalendarSummary(
        [FromQuery] string? scope = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? assigneeId = null,
        [FromQuery] bool? onlyMine = null,
        [FromQuery] bool includeCreatedByMe = false,
        CancellationToken cancellationToken = default)
    {
        var query = new GetCalendarSummaryQuery(
            scope,
            projectId,
            assigneeId,
            onlyMine,
            includeCreatedByMe);

        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("workload")]
    [Authorize(Policy = PermissionConstants.Project.ViewStatistic)]
    public async Task<IActionResult> GetCalendarWorkload(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] Guid? projectId = null,
        [FromQuery] DomainTaskStatus? status = null,
        [FromQuery] TaskPriority? priority = null,
        CancellationToken cancellationToken = default)
    {
        var query = new GetCalendarWorkloadQuery(
            startDate,
            endDate,
            projectId,
            status,
            priority);

        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("ai-summary")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetCalendarAiSummary(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] string? scope = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? assigneeId = null,
        [FromQuery] bool? onlyMine = null,
        [FromQuery] bool includeCreatedByMe = false,
        CancellationToken cancellationToken = default)
    {
        var query = new GetCalendarAiSummaryQuery(
            startDate,
            endDate,
            scope,
            projectId,
            assigneeId,
            onlyMine,
            includeCreatedByMe);

        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("tasks/{taskId:guid}/remind")]
    [Authorize(Policy = PermissionConstants.Task.Assign)]
    public async Task<IActionResult> RemindCalendarTask(
        [FromRoute] Guid taskId,
        [FromBody] RemindCalendarTaskRequest? request,
        CancellationToken cancellationToken = default)
    {
        var command = new RemindCalendarTaskCommand(
            taskId,
            request?.TargetScope ?? "project",
            request?.CustomMessage);

        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result, "Đã gửi thông báo nhắc việc realtime thành công.");
    }
}
