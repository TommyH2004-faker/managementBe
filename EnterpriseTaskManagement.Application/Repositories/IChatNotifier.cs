using EnterpriseTaskManagement.Application.Features.Chat;

namespace EnterpriseTaskManagement.Application.Repositories;
public interface IChatNotifier
{
    Task MessageReceivedAsync(Guid conversationId, MessageListItem message, CancellationToken cancellationToken = default);
    Task MessageChangedAsync(Guid conversationId, string eventName, MessageListItem message, CancellationToken cancellationToken = default);
    Task ConversationUpdatedAsync(Guid userId, object payload, CancellationToken cancellationToken = default);
    Task UnreadChangedAsync(Guid userId, Guid conversationId, int unreadCount, CancellationToken cancellationToken = default);
    Task MemberEventAsync(Guid conversationId, string eventName, object payload, CancellationToken cancellationToken = default);
}
