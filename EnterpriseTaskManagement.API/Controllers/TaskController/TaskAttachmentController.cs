using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.CreateAttachment;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.DeleteAttachment;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachments;
using EnterpriseTaskManagement.Infrastructure.Authentication;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

[ApiController]
[Route("api/v1")]
public sealed class TaskAttachmentController : ApiController
{
    private readonly IMediator _mediator;
    private readonly ICurrentUser _currentUser;

    public TaskAttachmentController(
        IMediator mediator,
        ICurrentUser currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    [HttpGet("tasks/{taskId:guid}/attachments")]
    public async Task<IActionResult> GetByTask(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetTaskAttachmentsQuery(taskId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("tasks/{taskId:guid}/attachments")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        Guid taskId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest("File is required.");

        if (!_currentUser.UserId.HasValue)
            return Unauthorized();

        var uploadedBy = _currentUser.UserId.Value;

        await using var stream = file.OpenReadStream();

        var result = await _mediator.Send(
            new CreateAttachmentCommand(
                taskId,
                file.FileName,
                file.FileName,
                file.ContentType,
                file.Length,
                stream,
                uploadedBy),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpDelete("attachments/{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new DeleteAttachmentCommand(id),
            cancellationToken);

        return HandleResult(result);
    }
}