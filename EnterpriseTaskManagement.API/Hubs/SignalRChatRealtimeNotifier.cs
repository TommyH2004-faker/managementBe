
using EnterpriseTaskManagement.Application.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace EnterpriseTaskManagement.API.Hubs;

public sealed class SignalRChatRealtimeNotifier : IChatRealtimeNotifier
{
    private readonly IHubContext<ChatHub> _hub;

    public SignalRChatRealtimeNotifier(IHubContext<ChatHub> hub) => _hub = hub;

    public Task ReactionChangedAsync(
        Guid conversationId,
        Guid messageId,
        Guid userId,
        int? reactionType,
        DateTime reactedAt,
        IReadOnlyCollection<Guid> recipientUserIds,
        CancellationToken cancellationToken)
        => _hub.Clients
            .Users(recipientUserIds.Select(id => id.ToString()))
            .SendAsync(
                "ReactionChanged",
                new
                {
                    conversationId,
                    messageId,
                    userId,
                    reactionType,
                    removed = reactionType is null,
                    reactedAt
                },
                cancellationToken);

    public Task ConversationDeletedAsync(
        Guid userId,
        Guid conversationId,
        CancellationToken cancellationToken)
        => _hub.Clients
            .Group(ChatHub.UserGroup(userId))
            .SendAsync("ConversationDeleted", conversationId, cancellationToken);
}