using EnterpriseTaskManagement.Domain.Entities.Communication;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public interface IChatRepository
{
    Task<List<ConversationListItem>> ListConversationsAsync(Guid userId, string? search, CancellationToken cancellationToken);
    Task<Conversation?> GetConversationAsync(Guid conversationId, bool tracking, CancellationToken cancellationToken);
    Task<Conversation?> GetDirectAsync(string directKey, bool tracking, CancellationToken cancellationToken);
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
    Task AddMessageAsync(Message message, CancellationToken cancellationToken);
}

public sealed record ConversationListItem(
    Guid Id,
    string Name,
    int ConversationType,
    Guid? ProjectId,
    Guid? DepartmentId,
    string? AvatarUrl,
    DateTime LastActivityAt,
    bool IsPinned,
    bool IsMuted,
    int MemberCount,
    int UnreadCount,
    LastMessageItem? LastMessage);

public sealed record LastMessageItem(
    Guid Id,
    Guid SenderId,
    string? Content,
    DateTime SentAt,
    bool IsDeleted);

public sealed record MessageListItem(
    Guid Id,
    Guid SenderId,
    string? Content,
    int MessageType,
    Guid? ClientMessageId,
    Guid? ReplyToMessageId,
    DateTime SentAt,
    DateTime? EditedAt,
    bool IsDeleted,
    ReplyPreviewItem? ReplyTo);

public sealed record ReplyPreviewItem(Guid Id, Guid SenderId, string? Content, bool IsDeleted);

public sealed record EmployeeSearchItem(
    Guid UserId,
    string FullName,
    string Username,
    string? AvatarUrl,
    Guid? DepartmentId,
    string? DepartmentName);
