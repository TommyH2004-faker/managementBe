using EnterpriseTaskManagement.Application.Features.AIChat.Commands.CreateConversation;
using EnterpriseTaskManagement.Application.Features.AIChat.Commands.DeleteConversation;
using EnterpriseTaskManagement.Application.Features.AIChat.Commands.RenameConversation;
using EnterpriseTaskManagement.Application.Features.AIChat.Commands.SendMessage;
using EnterpriseTaskManagement.Application.Features.AIChat.Queries.GetAIChatScope;
using EnterpriseTaskManagement.Application.Features.AIChat.Queries.GetConversations;
using EnterpriseTaskManagement.Application.Features.AIChat.Queries.GetMessages;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EnterpriseTaskManagement.API.Controllers.AIChatController;

/// <summary>
/// Controller quản lý AI Chatbot conversations và messages.
/// Prefix: /api/v1/ai-chat
/// </summary>
[ApiController]
[Route("ai-chat")]
[Authorize]
[Authorize(Policy = PermissionConstants.Chat.View)]
public sealed class AIChatController(IMediator mediator) : ApiController
{
    // ============================================================
    // SCOPE & CONVERSATIONS
    // ============================================================

    /// <summary>
    /// Lấy vai trò và phạm vi dữ liệu được phép tra cứu của tài khoản hiện tại.
    /// GET /api/v1/ai-chat/scope
    /// </summary>
    [HttpGet("scope")]
    public async Task<IActionResult> GetScope(
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAIChatScopeQuery(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Tạo hội thoại mới.
    /// POST /api/v1/ai-chat/conversations
    /// </summary>
    [HttpPost("conversations")]
    public async Task<IActionResult> CreateConversation(
        [FromBody] AIChatCreateConversationRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateConversationCommand(request.Title);

        var result = await mediator.Send(command, cancellationToken);

        return HandleResult(result);
    }

    /// <summary>
    /// Lấy danh sách hội thoại của user hiện tại (kèm số tin nhắn, preview và lọc theo từ khóa).
    /// GET /api/v1/ai-chat/conversations?search=...
    /// </summary>
    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new GetConversationsQuery(search),
            cancellationToken);

        return HandleResult(result);
    }

    /// <summary>
    /// Đổi tên hội thoại AI.
    /// PATCH /api/v1/ai-chat/conversations/{conversationId}
    /// </summary>
    [HttpPatch("conversations/{conversationId:guid}")]
    public async Task<IActionResult> RenameConversation(
        Guid conversationId,
        [FromBody] AIChatRenameConversationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new RenameConversationCommand(conversationId, request.Title),
            cancellationToken);

        return HandleResult(result);
    }

    /// <summary>
    /// Lấy lịch sử tin nhắn của hội thoại.
    /// GET /api/v1/ai-chat/conversations/{conversationId}/messages
    /// </summary>
    [HttpGet("conversations/{conversationId:guid}/messages")]
    public async Task<IActionResult> GetMessages(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new GetMessagesQuery(conversationId),
            cancellationToken);

        return HandleResult(result);
    }

    /// <summary>
    /// Gửi câu hỏi vào hội thoại và nhận câu trả lời AI.
    /// POST /api/v1/ai-chat/conversations/{conversationId}/messages
    /// </summary>
    [HttpPost("conversations/{conversationId:guid}/messages")]
    [EnableRateLimiting("ai-user")]
    public async Task<IActionResult> SendMessage(
        Guid conversationId,
        [FromBody] AIChatSendMessageRequest request,
        CancellationToken cancellationToken)
    {
        var command = new SendMessageCommand(
            conversationId,
            request.Message,
            request.IncludeSources);

        var result = await mediator.Send(command, cancellationToken);

        return HandleResult(result);
    }

    /// <summary>
    /// Xóa (ẩn) hội thoại.
    /// DELETE /api/v1/ai-chat/conversations/{conversationId}
    /// </summary>
    [HttpDelete("conversations/{conversationId:guid}")]
    public async Task<IActionResult> DeleteConversation(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new DeleteConversationCommand(conversationId),
            cancellationToken);

        return HandleResult(result);
    }
}

// ============================================================
// REQUEST DTOs (Controller-level)
// ============================================================

/// <summary>Request tạo hội thoại mới.</summary>
public sealed record AIChatCreateConversationRequest(string? Title);

/// <summary>Request đổi tên hội thoại.</summary>
public sealed record AIChatRenameConversationRequest(string Title);

/// <summary>Request gửi câu hỏi.</summary>
public sealed record AIChatSendMessageRequest(
    string Message,
    bool IncludeSources = true);

