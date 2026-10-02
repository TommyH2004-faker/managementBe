using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.Communication;

[ApiController]
[Authorize]
[Route("api/v1/conversations")]
public sealed class ConversationController : ControllerBase
{
    private readonly IMediator _mediator;
    public ConversationController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, CancellationToken cancellationToken)
        => await Send(new GetConversationsQuery(search), cancellationToken);

    [HttpGet("{conversationId:guid}")]
    public async Task<IActionResult> Get(Guid conversationId, CancellationToken cancellationToken)
        => await Send(new GetConversationQuery(conversationId), cancellationToken);

    [HttpGet("{conversationId:guid}/messages")]
    public async Task<IActionResult> Messages(Guid conversationId, [FromQuery] DateTime? before, [FromQuery] int limit = 30, CancellationToken cancellationToken = default)
        => await Send(new GetMessagesQuery(conversationId, before, limit), cancellationToken);

    [HttpPost("direct")]
    public async Task<IActionResult> Direct([FromBody] CreateDirectRequest request, CancellationToken cancellationToken)
        => await Send(new CreateDirectCommand(request.TargetUserId), cancellationToken);

    [HttpPost("group")]
    public async Task<IActionResult> Group([FromBody] CreateGroupRequest request, CancellationToken cancellationToken)
        => await Send(new CreateGroupCommand(request), cancellationToken);

    [HttpPost("{conversationId:guid}/messages")]
    public async Task<IActionResult> Send(Guid conversationId, [FromBody] SendMessageRequest request, CancellationToken cancellationToken)
        => await Send(new SendMessageCommand(conversationId, request.Content, request.ClientMessageId, request.ReplyToMessageId), cancellationToken);

    [HttpPut("messages/{messageId:guid}")]
    public async Task<IActionResult> EditMessage(Guid messageId, [FromBody] EditMessageRequest request, CancellationToken cancellationToken)
        => await Send(new EditMessageCommand(messageId, request.Content), cancellationToken);

    [HttpDelete("messages/{messageId:guid}")]
    public async Task<IActionResult> DeleteMessage(Guid messageId, CancellationToken cancellationToken)
        => await Send(new DeleteMessageCommand(messageId), cancellationToken);

    [HttpPost("{conversationId:guid}/read")]
    public async Task<IActionResult> Read(Guid conversationId, [FromBody] MarkReadRequest request, CancellationToken cancellationToken)
        => await Send(new MarkReadCommand(conversationId, request.LastMessageId), cancellationToken);

    [HttpPost("{conversationId:guid}/members")]
    public async Task<IActionResult> AddMembers(Guid conversationId, [FromBody] AddMembersRequest request, CancellationToken cancellationToken)
        => await Send(new AddMembersCommand(conversationId, request.UserIds), cancellationToken);

    [HttpDelete("{conversationId:guid}/members/{userId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid conversationId, Guid userId, CancellationToken cancellationToken)
        => await Send(new RemoveMemberCommand(conversationId, userId), cancellationToken);

    [HttpPut("{conversationId:guid}/members/{userId:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid conversationId, Guid userId, [FromBody] ChangeRoleRequest request, CancellationToken cancellationToken)
        => await Send(new ChangeMemberRoleCommand(conversationId, userId, request.Role), cancellationToken);

    [HttpPost("{conversationId:guid}/transfer-ownership")]
    public async Task<IActionResult> TransferOwnership(Guid conversationId, [FromBody] TransferOwnershipRequest request, CancellationToken cancellationToken)
        => await Send(new TransferOwnershipCommand(conversationId, request.NewOwnerUserId), cancellationToken);

    [HttpPut("{conversationId:guid}")]
    public async Task<IActionResult> Update(Guid conversationId, [FromBody] UpdateConversationRequest request, CancellationToken cancellationToken)
        => await Send(new UpdateConversationCommand(conversationId, request), cancellationToken);

    [HttpPost("{conversationId:guid}/archive")]
    public async Task<IActionResult> Archive(Guid conversationId, CancellationToken cancellationToken)
        => await Send(new ArchiveConversationCommand(conversationId, true), cancellationToken);

    [HttpPost("{conversationId:guid}/unarchive")]
    public async Task<IActionResult> Unarchive(Guid conversationId, CancellationToken cancellationToken)
        => await Send(new ArchiveConversationCommand(conversationId, false), cancellationToken);

    [HttpPut("{conversationId:guid}/preferences")]
    public async Task<IActionResult> Preferences(Guid conversationId, [FromBody] SetConversationPreferenceCommand request, CancellationToken cancellationToken)
        => await Send(request with { ConversationId = conversationId }, cancellationToken);

    private async Task<IActionResult> Send<T>(IRequest<T> request, CancellationToken cancellationToken) where T : class
    {
        var result = await _mediator.Send(request, cancellationToken);
        return result switch
        {
            EnterpriseTaskManagement.Domain.Common.Results.Result<ConversationDetail> detail => Handle(detail),
            EnterpriseTaskManagement.Domain.Common.Results.Result<IReadOnlyList<ConversationListItem>> list => Handle(list),
            EnterpriseTaskManagement.Domain.Common.Results.Result<IReadOnlyList<MessageListItem>> messages => Handle(messages),
            EnterpriseTaskManagement.Domain.Common.Results.Result<IReadOnlyList<EmployeeSearchItem>> employees => Handle(employees),
            EnterpriseTaskManagement.Domain.Common.Results.Result<MessageListItem> message => Handle(message),
            EnterpriseTaskManagement.Domain.Common.Results.Result success => Handle(success),
            _ => StatusCode(500)
        };
    }

    private IActionResult Handle(EnterpriseTaskManagement.Domain.Common.Results.Result result)
        => result.IsSuccess ? Ok(result) : Problem(result.Error.Description, statusCode: StatusCodeFor(result.Error.Type));

    private IActionResult Handle<T>(EnterpriseTaskManagement.Domain.Common.Results.Result<T> result)
        => result.IsSuccess ? Ok(result) : Problem(result.Error.Description, statusCode: StatusCodeFor(result.Error.Type));

    private static int StatusCodeFor(EnterpriseTaskManagement.Domain.Enums.ErrorType type) => type switch
    {
        EnterpriseTaskManagement.Domain.Enums.ErrorType.Validation => 400,
        EnterpriseTaskManagement.Domain.Enums.ErrorType.NotFound => 404,
        EnterpriseTaskManagement.Domain.Enums.ErrorType.Conflict => 409,
        EnterpriseTaskManagement.Domain.Enums.ErrorType.Forbidden => 403,
        EnterpriseTaskManagement.Domain.Enums.ErrorType.Unauthorized => 401,
        _ => 500
    };
}
