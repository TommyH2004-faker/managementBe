using EnterpriseTaskManagement.Application.Features.AIAssistant.Commands.BreakdownTask;
using EnterpriseTaskManagement.Application.Features.AIAssistant.Commands.DraftProjectTask;
using EnterpriseTaskManagement.Application.Features.AIAssistant.Commands.SummarizeTask;
using EnterpriseTaskManagement.Application.Features.AIAssistant.DTOs;
using EnterpriseTaskManagement.Application.Features.AIAssistant.Queries.ForecastProjectRisk;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EnterpriseTaskManagement.API.Controllers;

public sealed record BreakdownTaskApiRequest(
    bool AutoApply = false,
    IReadOnlyList<string>? Items = null);

public sealed record DraftProjectTaskApiRequest(
    string Prompt,
    Guid? BoardId = null,
    AIDraftTaskCurrentStateDto? CurrentDraft = null);

[Authorize]
[Authorize(Policy = PermissionConstants.Task.View)]
[ApiController]
[Route("api/v1/ai")]
[EnableRateLimiting("ai-user")]
public sealed class AIAssistantController(IMediator mediator) : ApiController
{
    /// <summary>
    /// AI phân rã công việc thành checklist chi tiết.
    /// POST /api/v1/ai/tasks/{taskId}/breakdown
    /// </summary>
    [HttpPost("tasks/{taskId:guid}/breakdown")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> BreakdownTask(
        Guid taskId,
        [FromBody] BreakdownTaskApiRequest? request,
        CancellationToken cancellationToken)
    {
        var command = new BreakdownTaskCommand(taskId, request?.AutoApply ?? false, request?.Items);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// AI tóm tắt các cuộc thảo luận/bình luận trong công việc.
    /// POST /api/v1/ai/tasks/{taskId}/summarize
    /// </summary>
    [HttpPost("tasks/{taskId:guid}/summarize")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> SummarizeTask(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var command = new SummarizeTaskCommand(taskId);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// AI dự báo rủi ro trễ hạn và đề xuất giải pháp cho dự án.
    /// GET /api/v1/ai/projects/{projectId}/risk-forecast
    /// </summary>
    [HttpGet("projects/{projectId:guid}/risk-forecast")]
    [Authorize(Policy = PermissionConstants.Project.ViewStatistic)]
    public async Task<IActionResult> ForecastProjectRisk(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var query = new ForecastProjectRiskQuery(projectId);
        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// AI gợi ý và trích xuất thông tin tạo công việc nhanh từ mô tả hội thoại tự nhiên.
    /// POST /api/v1/ai/projects/{projectId}/draft-task
    /// </summary>
    [HttpPost("projects/{projectId:guid}/draft-task")]
    [Authorize(Policy = PermissionConstants.Task.Create)]
    public async Task<IActionResult> DraftProjectTask(
        Guid projectId,
        [FromBody] DraftProjectTaskApiRequest request,
        CancellationToken cancellationToken)
    {
        var command = new DraftProjectTaskCommand(
            projectId,
            request.BoardId,
            request.Prompt,
            request.CurrentDraft);
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
}
