using EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardTasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.BoardController;

[Route("api/v1/boards")]
[Authorize]
public sealed class BoardController(IMediator mediator) : ApiController
{
    [HttpGet("{projectId:guid}/{boardId:guid}/tasks")]
    public async Task<IActionResult> GetTasks(
        Guid projectId,
        Guid boardId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new BoardTasksQuery(projectId, boardId),
            cancellationToken);

        return HandleResult(result);
    }
}