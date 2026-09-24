using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.CreateComment;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.DeleteComment;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.UpdateComment;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Queries.GetComment;
using MediatR;
using Microsoft.AspNetCore.Mvc;
[ApiController]
[Route("api/v1")]
public class CommentController : ApiController
{
    private readonly IMediator _mediator;

    public CommentController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("tasks/{taskId:guid}/comments")]
    public async Task<IActionResult> GetByTask(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetTaskCommentsQuery(taskId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("tasks/{taskId:guid}/comments")]
    public async Task<IActionResult> Create(
        Guid taskId,
        [FromBody] CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new CreateCommentCommand(
                taskId,
                request.EmployeeId,
                request.Content),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPut("comments/{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new UpdateCommentCommand(
                id,
                request.Content),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpDelete("comments/{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new DeleteCommentCommand(id),
            cancellationToken);

        return HandleResult(result);
    }

public sealed record CreateCommentRequest(
    Guid EmployeeId,
    string Content);

public sealed record UpdateCommentRequest(
    string Content);

}