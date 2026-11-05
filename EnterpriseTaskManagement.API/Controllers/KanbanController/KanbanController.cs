

using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.Application.Handle.kanbans.Command.CreateBoard;
using EnterpriseTaskManagement.Application.Handle.kanbans.Queries.GetKanbanBoardDetail;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.ProjectTaskQueries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
[ApiController]
[Route("api/v1/projects")]
[Authorize]
public class KanbanController : ApiController
{
    private readonly IMediator _mediator;

    public KanbanController(IMediator mediator)
    {
        _mediator = mediator;
    }


    [HttpPost("{projectId:guid}/boards")]
    public async Task<IActionResult> CreateBoard(
        Guid projectId,
        [FromBody] CreateBoardCommand command,
        CancellationToken cancellationToken)
    {
        var request = command with
        {
            ProjectId = projectId
        };

        var result = await _mediator.Send(
            request,
            cancellationToken);

        return HandleResult(result);
    }
    [HttpGet("{projectId:guid}/tasks")]
    public async Task<IActionResult> GetProjectTasks(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new ProjectTasksQuery(projectId),
            cancellationToken);

        return result.IsSuccess
            ? Ok(result)
            : BadRequest(result);
    }


}