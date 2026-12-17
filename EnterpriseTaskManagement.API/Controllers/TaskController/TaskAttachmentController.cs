using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.CreateAttachment;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.DeleteAttachment;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAllAttachments;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachmentContentQuery;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.TaskController;

[ApiController]
[Authorize]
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
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetByTask(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetTaskAttachmentsQuery(taskId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("tasks/{taskId:guid}/attachments/{attachmentId:guid}/content")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetContent(
        Guid taskId,
        Guid attachmentId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetAttachmentContentQuery(taskId, attachmentId),
            cancellationToken);

        if (result.IsFailure)
            return HandleResult(result);

        var dto = result.Value;

        // Không tin ContentType do client gửi lúc upload.
        // Chỉ PDF và ảnh được hiển thị inline, còn lại ép tải về.
        var extension = Path.GetExtension(dto.FileName).ToLowerInvariant();

        var safeContentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            _ => null
        };

        var disposition = safeContentType is null ? "attachment" : "inline";

        Response.Headers["Content-Disposition"] =
            $"{disposition}; filename*=UTF-8''{Uri.EscapeDataString(dto.FileName)}";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";

        return File(dto.Content, safeContentType ?? "application/octet-stream");
    }

    [HttpPost("tasks/{taskId:guid}/attachments")]
    [Authorize(Policy = PermissionConstants.Task.Update)]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        Guid taskId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return HandleResult(
                Domain.Common.Results.Result.Failure(
                    new Domain.Common.Results.Error(
                        "Attachment.FileRequired",
                        "Vui lòng chọn tệp tin hợp lệ để tải lên.",
                        Domain.Enums.ErrorType.Validation)));
        }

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
    [Authorize(Policy = PermissionConstants.Task.Update)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new DeleteAttachmentCommand(id),
            cancellationToken);

        return HandleResult(result);
    }
    [HttpGet("attachments")]
    [Authorize(Policy = PermissionConstants.Task.View)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetAllAttachmentsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);

        return HandleResult(result);
    }
}