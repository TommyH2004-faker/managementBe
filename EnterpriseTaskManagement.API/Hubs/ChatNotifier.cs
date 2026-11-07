using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace EnterpriseTaskManagement.API.Hubs;

public sealed class ChatNotifier : IChatNotifier
{
    private readonly IHubContext<ChatHub> _hub;
    private readonly IChatConnectionTracker _tracker;

    public ChatNotifier(IHubContext<ChatHub> hub, IChatConnectionTracker tracker)
    {
        _hub = hub;
        _tracker = tracker;
    }

    public Task MessageReceivedAsync(Guid conversationId, MessageListItem message, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(ChatHub.ConversationGroup(conversationId)).SendAsync("MessageReceived", message, cancellationToken);

    public Task MessageChangedAsync(Guid conversationId, string eventName, MessageListItem message, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(ChatHub.ConversationGroup(conversationId)).SendAsync(eventName, message, cancellationToken);

    public Task ConversationUpdatedAsync(Guid userId, object payload, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(ChatHub.UserGroup(userId)).SendAsync("ConversationUpdated", payload, cancellationToken);

    public async Task ConversationUpdatedAsync(Guid conversationId, IEnumerable<Guid> recipientUserIds, string reason, CancellationToken cancellationToken = default)
    {
        var payload = new { conversationId, reason };
        foreach (var userId in recipientUserIds.Distinct())
        {
            await _hub.Clients.Group(ChatHub.UserGroup(userId)).SendAsync("ConversationUpdated", payload, cancellationToken);
        }
    }

    public async Task ConversationMemberRemovedAsync(Guid userId, Guid conversationId, string reason, CancellationToken cancellationToken = default)
    {
        var payload = new { conversationId, reason };
        await _hub.Clients.Group(ChatHub.UserGroup(userId)).SendAsync("ConversationMemberRemoved", payload, cancellationToken);

        var connections = _tracker.GetConnections(userId);
        var groupName = ChatHub.ConversationGroup(conversationId);
        foreach (var connId in connections)
        {
            try
            {
                await _hub.Groups.RemoveFromGroupAsync(connId, groupName, cancellationToken);
            }
            catch
            {
                // ignore
            }
        }
    }

    public async Task ConversationDeletedAsync(Guid conversationId, IEnumerable<Guid> recipientUserIds, CancellationToken cancellationToken = default)
    {
        var groupName = ChatHub.ConversationGroup(conversationId);
        foreach (var userId in recipientUserIds.Distinct())
        {
            await _hub.Clients.Group(ChatHub.UserGroup(userId)).SendAsync("ConversationDeleted", conversationId, cancellationToken);
            var connections = _tracker.GetConnections(userId);
            foreach (var connId in connections)
            {
                try
                {
                    await _hub.Groups.RemoveFromGroupAsync(connId, groupName, cancellationToken);
                }
                catch
                {
                    // ignore
                }
            }
        }
    }

    public Task UnreadChangedAsync(Guid userId, Guid conversationId, int unreadCount, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(ChatHub.UserGroup(userId)).SendAsync("UnreadChanged", new { conversationId, unreadCount }, cancellationToken);

    public Task MemberEventAsync(Guid conversationId, string eventName, object payload, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(ChatHub.ConversationGroup(conversationId)).SendAsync(eventName, payload, cancellationToken);
}
