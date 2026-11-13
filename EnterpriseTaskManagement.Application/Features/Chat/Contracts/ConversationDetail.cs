using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record ConversationDetail(
    Guid Id,
    string Name,
    ConversationType ConversationType,
    Guid? ProjectId,
    Guid? DepartmentId,
    string? Description,
    string? AvatarUrl,
    DateTime LastActivityAt,
    IReadOnlyList<ConversationMemberDetail> Members,
    Guid? OtherUserId = null,
    DateTime? OtherUserLastLoginAt = null)
{
    /// <summary>Tôi đã lưu trữ (ẩn) hội thoại này.</summary>
    public bool IsHidden { get; init; }

    /// <summary>Nhóm đã bị giải tán (Owner có thể khôi phục).</summary>
    public bool IsArchived { get; init; }
}
