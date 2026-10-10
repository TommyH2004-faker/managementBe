namespace EnterpriseTaskManagement.Application.Repositories;
public interface IChatRealtimeNotifier
{
    /// reactionType = null nghĩa là reaction đã bị gỡ.
    Task ReactionChangedAsync(
        Guid conversationId,
        Guid messageId,
        Guid userId,
        int? reactionType,
        DateTime reactedAt,
        IReadOnlyCollection<Guid> recipientUserIds,
        CancellationToken cancellationToken);

    /// Báo cho mọi thiết bị của người dùng gỡ đoạn chat khỏi danh sách.
    Task ConversationDeletedAsync(
        Guid userId,
        Guid conversationId,
        CancellationToken cancellationToken);
}