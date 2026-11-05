// using EnterpriseTaskManagement.API.Controllers;
// using EnterpriseTaskManagement.Application.Abstractions.Authentication;
// using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.CreateComment;
// using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.DeleteComment;
// using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.UpdateComment;
// using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Queries.GetComment;
// using MediatR;
// using Microsoft.AspNetCore.Authorization;
// using Microsoft.AspNetCore.Mvc;
// [ApiController]
// [Route("api/v1")]
// [Authorize]
// public class CommentController : ApiController
// {
//     private readonly IMediator _mediator;
//     private readonly ICurrentUser _currentUser;

//     public CommentController(IMediator mediator, ICurrentUser currentUser)
//     {
//         _mediator = mediator;
//         _currentUser = currentUser;
//     }

//     [HttpGet("tasks/{taskId:guid}/comments")]
//     public async Task<IActionResult> GetByTask(
//         Guid taskId,
//         CancellationToken cancellationToken)
//     {
//         var result = await _mediator.Send(
//             new GetTaskCommentsQuery(taskId),
//             cancellationToken);

//         return HandleResult(result);
//     }

//   [HttpPost("tasks/{taskId:guid}/comments")]
//     public async Task<IActionResult> Create(
//         Guid taskId,
//         [FromBody] CreateCommentRequest request,
//         CancellationToken cancellationToken)
//     {
//         var employeeId = _currentUser.UserId;

//         if (employeeId is null)
//         {
//             return Unauthorized();
//         }

//         var result = await _mediator.Send(
//             new CreateCommentCommand(
//                 taskId,
//                 employeeId.Value,
//                 request.Content,
//                 request.MentionedEmployeeIds),
//             cancellationToken);

//         return HandleResult(result);
//     }

//     [HttpPut("comments/{id:guid}")]
//     public async Task<IActionResult> Update(
//         Guid id,
//         [FromBody] UpdateCommentRequest request,
//         CancellationToken cancellationToken)
//     {
//         var result = await _mediator.Send(
//             new UpdateCommentCommand(
//                 id,
//                 request.Content),
//             cancellationToken);

//         return HandleResult(result);
//     }

//     [HttpDelete("comments/{id:guid}")]
//     public async Task<IActionResult> Delete(
//         Guid id,
//         CancellationToken cancellationToken)
//     {
//         var result = await _mediator.Send(
//             new DeleteCommentCommand(id),
//             cancellationToken);

//         return HandleResult(result);
//     }

// public sealed record CreateCommentRequest(
//     string Content,
//     List<Guid>? MentionedEmployeeIds = null);

// public sealed record UpdateCommentRequest(
//     string Content);

// }
using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.CreateComment;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.DeleteComment;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.UpdateComment;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Queries.GetComment;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/v1")]
[Authorize]
public class CommentController : ApiController
{
    private readonly IMediator _mediator;
    private readonly ICurrentUser _currentUser;

    public CommentController(
        IMediator mediator,
        ICurrentUser currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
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
        var employeeId = _currentUser.UserId;

        if (employeeId is null)
        {
            return Unauthorized();
        }

        var result = await _mediator.Send(
            new CreateCommentCommand(
                taskId,
                employeeId.Value,
                request.Content,
                request.ParentCommentId,
                request.MentionedEmployeeIds),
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
}

public sealed record CreateCommentRequest(
    string Content,
    Guid? ParentCommentId = null,
    List<Guid>? MentionedEmployeeIds = null);

public sealed record UpdateCommentRequest(
    string Content);