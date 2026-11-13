using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record ConversationMemberDetail(
    Guid UserId,
    string FullName,
    ConversationMemberRole Role,
    bool IsActive,
    DateTime JoinedAt,
    bool IsMuted,
    bool IsPinned,
    DateTime? LastLoginAt = null
);
