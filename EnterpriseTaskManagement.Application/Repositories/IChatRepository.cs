using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Domain.Entities.Communication;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IChatRepository
{
    Task<List<ConversationListItem>> ListConversationsAsync(Guid userId, string? search, string? scope, CancellationToken cancellationToken);
    Task<List<Guid>> UnhideMembersAsync(Guid conversationId, CancellationToken cancellationToken);
    Task<Conversation?> GetConversationAsync(Guid conversationId, bool tracking, CancellationToken cancellationToken);
    Task<Conversation?> GetDirectAsync(string directKey, bool tracking, CancellationToken cancellationToken);
    Task<string?> GetOtherMemberNameAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken);
    Task<bool> IsActiveUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> IsActiveMemberAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken);
    Task<ConversationMember?> GetMemberAsync(Guid conversationId, Guid userId, bool tracking, CancellationToken cancellationToken);
    Task<List<Guid>> GetActiveMemberIdsAsync(Guid conversationId, CancellationToken cancellationToken);
    Task<List<MessageListItem>> GetMessagesAsync(Guid conversationId, Guid userId, DateTime? before, int limit, CancellationToken cancellationToken);
    Task<Message?> GetMessageAsync(Guid messageId, bool tracking, CancellationToken cancellationToken);
    Task<Message?> GetMessageByClientIdAsync(Guid conversationId, Guid senderId, Guid clientMessageId, CancellationToken cancellationToken);
    Task<bool> ReplyExistsInConversationAsync(Guid conversationId, Guid messageId, CancellationToken cancellationToken);
    Task<List<EmployeeSearchItem>> SearchEmployeesAsync(Guid currentUserId, string? search, Guid? departmentId, CancellationToken cancellationToken);
    Task AddConversationAsync(Conversation conversation, CancellationToken cancellationToken);
    Task AddMemberAsync(ConversationMember member, CancellationToken cancellationToken);
    Task AddMessageAsync(Message message, CancellationToken cancellationToken);
    Task<MessageReaction?> GetReactionAsync(
    Guid messageId,
    Guid userId,
    bool tracking,
    CancellationToken cancellationToken);
    Task<List<MessageReaction>> GetMessageReactionsAsync(
    Guid messageId,
    CancellationToken cancellationToken);
    Task AddReactionAsync(
        MessageReaction reaction,
        CancellationToken cancellationToken);

    Task RemoveReactionAsync(
        MessageReaction reaction,
        CancellationToken cancellationToken);
        Task AddAttachmentAsync(
        MessageAttachment attachment,
        CancellationToken cancellationToken);

    Task<MessageAttachment?> GetAttachmentAsync(
        Guid id,
        bool tracking,
        CancellationToken cancellationToken);

    Task<List<MessageAttachment>> GetAttachmentsAsync(
        IReadOnlyCollection<Guid> ids,
        bool tracking,
        CancellationToken cancellationToken);
    Task AddMentionAsync(MessageMention mention, CancellationToken cancellationToken);

    Task<Dictionary<Guid, string>> GetUserNamesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);

    Task<Dictionary<Guid, DateTime?>> GetUserLastSeenAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);
    }

