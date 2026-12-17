using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.Chat.Commands.UploadAttachment;
using EnterpriseTaskManagement.Application.Features.Chat.Queries.DownloadAttachmentQuery;
using EnterpriseTaskManagement.Application.Features.ConversationChat.Command.HideConversation;
using EnterpriseTaskManagement.Application.Features.ConversationChat.Command.UnhideConversation;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.Communication;

[Authorize]
[Authorize(Policy = PermissionConstants.Chat.View)]
[Route("api/v1/conversations")]
public sealed class ConversationController : ApiController
{
    private readonly IMediator _mediator;

    public ConversationController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] string? scope,
        CancellationToken cancellationToken)
        => Dispatch(new GetConversationsQuery(search, scope), cancellationToken);

    /// <summary>Bỏ lưu trữ hội thoại (đưa lại danh sách chính của riêng tôi).</summary>
    [HttpPost("{conversationId:guid}/unhide")]
    public Task<IActionResult> Unhide(Guid conversationId, CancellationToken cancellationToken)
        => Dispatch(new UnhideConversationCommand(conversationId), cancellationToken);

    [HttpGet("{conversationId:guid}")]
    public Task<IActionResult> Get(Guid conversationId, CancellationToken cancellationToken)
        => Dispatch(new GetConversationQuery(conversationId), cancellationToken);

    [HttpGet("{conversationId:guid}/messages")]
    public Task<IActionResult> Messages(
        Guid conversationId,
        [FromQuery] DateTime? before,
        [FromQuery] int limit = 30,
        CancellationToken cancellationToken = default)
        => Dispatch(new GetMessagesQuery(conversationId, before, limit), cancellationToken);

    [HttpPost("direct")]
    public Task<IActionResult> Direct([FromBody] CreateDirectRequest request, CancellationToken cancellationToken)
        => Dispatch(new CreateDirectCommand(request.TargetUserId), cancellationToken);

    [HttpPost("group")]
    [Authorize(Policy = PermissionConstants.Chat.CreateGroup)]
    public Task<IActionResult> Group([FromBody] CreateGroupRequest request, CancellationToken cancellationToken)
        => Dispatch(new CreateGroupCommand(request), cancellationToken);

    [HttpPost("{conversationId:guid}/messages")]
    public Task<IActionResult> SendMessage(
        Guid conversationId,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
        => Dispatch(
            new SendMessageCommand(
                conversationId,
                request.Content ?? string.Empty,
                request.ClientMessageId,
                request.ReplyToMessageId,
                request.MentionedUserIds ?? new List<Guid>(),
                request.AttachmentIds ?? new List<Guid>()),
            cancellationToken);
    [HttpPut("messages/{messageId:guid}")]
    public Task<IActionResult> EditMessage(
        Guid messageId,
        [FromBody] EditMessageRequest request,
        CancellationToken cancellationToken)
        => Dispatch(new EditMessageCommand(messageId, request.Content), cancellationToken);

    [HttpDelete("messages/{messageId:guid}")]
    public Task<IActionResult> DeleteMessage(Guid messageId, CancellationToken cancellationToken)
        => Dispatch(new DeleteMessageCommand(messageId), cancellationToken);

    [HttpPost("{conversationId:guid}/read")]
    public Task<IActionResult> Read(
        Guid conversationId,
        [FromBody] MarkReadRequest request,
        CancellationToken cancellationToken)
        => Dispatch(new MarkReadCommand(conversationId, request.LastMessageId), cancellationToken);

    [HttpPost("{conversationId:guid}/members")]
    public Task<IActionResult> AddMembers(
        Guid conversationId,
        [FromBody] AddMembersRequest request,
        CancellationToken cancellationToken)
        => Dispatch(new AddMembersCommand(conversationId, request.UserIds), cancellationToken);

    [HttpDelete("{conversationId:guid}/members/{userId:guid}")]
    public Task<IActionResult> RemoveMember(Guid conversationId, Guid userId, CancellationToken cancellationToken)
        => Dispatch(new RemoveMemberCommand(conversationId, userId), cancellationToken);

    [HttpPut("{conversationId:guid}/members/{userId:guid}/role")]
    public Task<IActionResult> ChangeRole(
        Guid conversationId,
        Guid userId,
        [FromBody] ChangeRoleRequest request,
        CancellationToken cancellationToken)
        => Dispatch(new ChangeMemberRoleCommand(conversationId, userId, request.Role), cancellationToken);

    [HttpPost("{conversationId:guid}/transfer-ownership")]
    public Task<IActionResult> TransferOwnership(
        Guid conversationId,
        [FromBody] TransferOwnershipRequest request,
        CancellationToken cancellationToken)
        => Dispatch(new TransferOwnershipCommand(conversationId, request.NewOwnerUserId), cancellationToken);

    [HttpPut("{conversationId:guid}")]
    public Task<IActionResult> Update(
        Guid conversationId,
        [FromBody] UpdateConversationRequest request,
        CancellationToken cancellationToken)
        => Dispatch(new UpdateConversationCommand(conversationId, request), cancellationToken);

    [HttpPost("{conversationId:guid}/archive")]
    public Task<IActionResult> Archive(Guid conversationId, CancellationToken cancellationToken)
        => Dispatch(new ArchiveConversationCommand(conversationId, true), cancellationToken);

    [HttpPost("{conversationId:guid}/unarchive")]
    public Task<IActionResult> Unarchive(Guid conversationId, CancellationToken cancellationToken)
        => Dispatch(new ArchiveConversationCommand(conversationId, false), cancellationToken);

    [HttpPut("{conversationId:guid}/preferences")]
    public Task<IActionResult> Preferences(
        Guid conversationId,
        [FromBody] SetConversationPreferenceCommand request,
        CancellationToken cancellationToken)
        => Dispatch(request with { ConversationId = conversationId }, cancellationToken);

    // ----- helpers -----

    // Request trả về Result<T>
    private async Task<IActionResult> Dispatch<T>(
        IRequest<Result<T>> request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request, cancellationToken);
        return HandleResult(result);
    }

    // Request trả về Result (không có data)
    private async Task<IActionResult> Dispatch(
        IRequest<Result> request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request, cancellationToken);
        return HandleResult(result);
    }
    [HttpPost("{conversationId:guid}/attachments")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(21 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 21 * 1024 * 1024)]
    public async Task<IActionResult> UploadAttachment(
        Guid conversationId,
        [FromForm] UploadAttachmentRequest request,
        CancellationToken cancellationToken)
    {
        var file = request.File;

        if (file is null || file.Length == 0)
            return BadRequest(new { message = "File is required." });

        await using var stream = file.OpenReadStream();

        var result = await _mediator.Send(
            new UploadAttachmentCommand(
                conversationId,
                stream,
                file.FileName,
                file.Length),
            cancellationToken);

        return HandleResult(result);
    }
    public sealed class UploadAttachmentRequest
{
    public IFormFile? File { get; set; }
}
[HttpGet("/api/v1/attachments/{attachmentId:guid}/download")]
public async Task<IActionResult> DownloadAttachment(Guid attachmentId, CancellationToken cancellationToken)
{
    var result = await _mediator.Send(new DownloadAttachmentQuery(attachmentId), cancellationToken);
    if (result.IsFailure) return HandleResult(result);

    var file = result.Value;
    return File(file.Content, file.ContentType, file.FileName);
}
[HttpDelete("{conversationId:guid}")]
public Task<IActionResult> HideConversation(
    Guid conversationId,
    CancellationToken cancellationToken)
{
    return Dispatch(
        new HideConversationCommand(conversationId),
        cancellationToken);
}
}