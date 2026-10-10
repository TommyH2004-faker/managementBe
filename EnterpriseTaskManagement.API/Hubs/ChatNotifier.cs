using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace EnterpriseTaskManagement.API.Hubs;

public sealed class ChatNotifier : IChatNotifier
{
    private readonly IHubContext<ChatHub> _hub;
    public ChatNotifier(IHubContext<ChatHub> hub) => _hub = hub;

    public Task MessageReceivedAsync(Guid conversationId, MessageListItem message, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(ChatHub.ConversationGroup(conversationId)).SendAsync("MessageReceived", message, cancellationToken);

    public Task MessageChangedAsync(Guid conversationId, string eventName, MessageListItem message, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(ChatHub.ConversationGroup(conversationId)).SendAsync(eventName, message, cancellationToken);

    public Task ConversationUpdatedAsync(Guid userId, object payload, CancellationToken cancellationToken = default)
        => _hub.Clients.User(userId.ToString()).SendAsync("ConversationUpdated", payload, cancellationToken);

    public Task UnreadChangedAsync(Guid userId, Guid conversationId, int unreadCount, CancellationToken cancellationToken = default)
        => _hub.Clients.User(userId.ToString()).SendAsync("UnreadChanged", new { conversationId, unreadCount }, cancellationToken);

    public Task MemberEventAsync(Guid conversationId, string eventName, object payload, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(ChatHub.ConversationGroup(conversationId)).SendAsync(eventName, payload, cancellationToken);
}
