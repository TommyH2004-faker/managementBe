using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EnterpriseTaskManagement.API.Hubs;

[Authorize]
public sealed class ChatHub : Hub
{
    private readonly IMediator _mediator;
    private readonly IChatRepository _chats;
    private readonly ICurrentUser _currentUser;
    private readonly IChatConnectionTracker _tracker;

    public ChatHub(
        IMediator mediator,
        IChatRepository chats,
        ICurrentUser currentUser,
        IChatConnectionTracker tracker)
    {
        _mediator = mediator;
        _chats = chats;
        _currentUser = currentUser;
        _tracker = tracker;
    }

    public static string UserGroup(Guid userId) => $"user:{userId}";
    public static string ConversationGroup(Guid conversationId) => $"conversation:{conversationId}";

    public override async Task OnConnectedAsync()
    {
        if (_currentUser.UserId is Guid userId && userId != Guid.Empty)
        {
            _tracker.Add(userId, Context.ConnectionId);
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (_currentUser.UserId is Guid userId && userId != Guid.Empty)
        {
            _tracker.Remove(userId, Context.ConnectionId);
        }
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinConversation(Guid conversationId)
    {
        if (_currentUser.UserId is not Guid userId ||
            !await _chats.IsActiveMemberAsync(conversationId, userId, Context.ConnectionAborted))
            throw new HubException("You are not an active member of this conversation.");

        await Groups.AddToGroupAsync(Context.ConnectionId, ConversationGroup(conversationId), Context.ConnectionAborted);
    }

    public Task LeaveConversation(Guid conversationId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, ConversationGroup(conversationId), Context.ConnectionAborted);

       public async Task<MessageListItem> SendMessage(
        Guid conversationId,
        string content,
        Guid? clientMessageId = null,
        Guid? replyToMessageId = null,
        List<Guid>? mentionedUserIds = null,
        List<Guid>? attachmentIds = null)
    {
        var result = await _mediator.Send(
            new SendMessageCommand(
                conversationId,
                content ?? string.Empty,
                clientMessageId,
                replyToMessageId,
                mentionedUserIds ?? new List<Guid>(),
                attachmentIds ?? new List<Guid>()),
            Context.ConnectionAborted);

        if (result.IsFailure) throw new HubException(result.Error.Description);
        return result.Value;
    }

    public async Task MarkAsRead(Guid conversationId, Guid lastMessageId)
    {
        var result = await _mediator.Send(new MarkReadCommand(conversationId, lastMessageId), Context.ConnectionAborted);
        if (result.IsFailure) throw new HubException(result.Error.Description);
    }

    public async Task Typing(Guid conversationId)
        => await BroadcastTyping(conversationId, true);

    public async Task StopTyping(Guid conversationId)
        => await BroadcastTyping(conversationId, false);

    private async Task BroadcastTyping(Guid conversationId, bool isTyping)
    {
        if (_currentUser.UserId is not Guid userId || !await _chats.IsActiveMemberAsync(conversationId, userId, Context.ConnectionAborted))
            throw new HubException("You are not an active member of this conversation.");
        await Clients.OthersInGroup(ConversationGroup(conversationId)).SendAsync("Typing", new { conversationId, userId, isTyping }, Context.ConnectionAborted);
    }

}
