namespace EnterpriseTaskManagement.Application.Features.Chat;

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
    LastMessageItem? LastMessage,
    Guid? OtherUserId = null,
    DateTime? OtherUserLastLoginAt = null);
