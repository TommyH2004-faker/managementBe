using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.ConversationChat.Command.AddReaction;
using EnterpriseTaskManagement.Application.Features.ConversationChat.Command.RemoveReacttion;
using EnterpriseTaskManagement.Application.Features.ConversationChat.Queries.GetMessageQuery;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.Communication;

[Authorize]
[Authorize(Policy = PermissionConstants.Chat.View)]
[Route("api/v1/messages")]
public sealed class MessageReactionController : ApiController
{
    private readonly IMediator _mediator;

    public MessageReactionController(IMediator mediator) => _mediator = mediator;

    // =========================================================
    // PUT /api/v1/messages/{messageId}/reactions
    // Thêm reaction hoặc đổi reaction hiện tại
    // =========================================================

    [HttpPut("{messageId:guid}/reactions")]
    public async Task<IActionResult> AddReaction(
        Guid messageId,
        [FromBody] AddReactionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new AddReactionCommand(
                messageId,
                request.ReactionType),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // DELETE /api/v1/messages/{messageId}/reactions
    // Xóa reaction của CurrentUser
    // =========================================================

    [HttpDelete("{messageId:guid}/reactions")]
    public async Task<IActionResult> RemoveReaction(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new RemoveReactionCommand(messageId),
            cancellationToken);

        return HandleResult(result);
    }

    // =========================================================
    // GET /api/v1/messages/{messageId}/reactions
    // Lấy toàn bộ reaction của message
    // =========================================================

    [HttpGet("{messageId:guid}/reactions")]
    public async Task<IActionResult> GetReactions(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetMessageReactionsQuery(messageId),
            cancellationToken);

        return HandleResult(result);
    }
}
public sealed record AddReactionRequest(
    MessageReactionType ReactionType);