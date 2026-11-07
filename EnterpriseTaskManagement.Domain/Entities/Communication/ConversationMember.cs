using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Thành viên của cuộc hội thoại. Đây là nơi duy nhất xác định "ai thuộc conversation".
/// UserId = User.Id = EmployeeProfile.UserId = JWT sub.
/// Tên/avatar/phòng ban lấy bằng cách join EmployeeProfile theo UserId (không đặt navigation ở đây).
/// </summary>
public sealed class ConversationMember : BaseEntity
{
    private ConversationMember()
    {
    }

    private ConversationMember(
        Guid conversationId,
        Guid userId,
        ConversationMemberRole role,
        Guid invitedBy)
    {
        ConversationId = conversationId;
        UserId = userId;
        Role = role;
        InvitedBy = invitedBy;
        JoinedAt = DateTime.UtcNow;
        IsActive = true;
        IsMuted = false;
        IsPinned = false;
    }

    public Guid ConversationId { get; private set; }

    /// <summary>User.Id của người tham gia.</summary>
    public Guid UserId { get; private set; }

    public ConversationMemberRole Role { get; private set; }

    /// <summary>Người mời (người tạo group tự mời chính mình).</summary>
    public Guid InvitedBy { get; private set; }

    /// <summary>
    /// Thời điểm vào nhóm. Quy ước: chỉ thấy tin có SentAt >= JoinedAt.
    /// </summary>
    public DateTime JoinedAt { get; private set; }

    public DateTime? LeftAt { get; private set; }
    public bool IsHidden { get; private set; } = false;

    public DateTime? HiddenAt { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>
    /// SentAt của tin nhắn đọc cuối cùng (KHÔNG phải thời điểm bấm đọc).
    /// Dùng để tính unread: SentAt > COALESCE(LastReadAt, JoinedAt).
    /// </summary>
    public DateTime? LastReadAt { get; private set; }

    public Guid? LastReadMessageId { get; private set; }

    public bool IsMuted { get; private set; }

    public bool IsPinned { get; private set; }

    /// <summary>
    /// Owner hoặc Administrator. Property chỉ có getter nên EF không map.
    /// Handler có thể dùng để quyết định canDeleteOthers khi xóa tin mà không cần load cả aggregate.
    /// </summary>
    public bool IsManager =>
        Role == ConversationMemberRole.Owner ||
        Role == ConversationMemberRole.Administrator;

    /// <summary>
    /// Chỉ Conversation (aggregate root) được tạo member.
    /// </summary>
    internal static Result<ConversationMember> Create(
        Guid conversationId,
        Guid userId,
        ConversationMemberRole role,
        Guid invitedBy)
    {
        if (conversationId == Guid.Empty ||
            userId == Guid.Empty ||
            invitedBy == Guid.Empty)
        {
            return Result.Failure<ConversationMember>(ChatErrors.InvalidUser);
        }

        return Result.Success(
            new ConversationMember(conversationId, userId, role, invitedBy));
    }

    internal Result ChangeRole(ConversationMemberRole role)
    {
        Role = role;

        return Result.Success();
    }

    /// <summary>
    /// Đánh dấu đã đọc đến tin có SentAt = messageSentAt. Chỉ cho tiến lên, không lùi.
    /// </summary>
    public Result UpdateLastRead(Guid messageId, DateTime messageSentAt)
    {
        if (messageId == Guid.Empty)
            return Result.Failure(ChatErrors.InvalidMessage);

        if (LastReadAt.HasValue && messageSentAt <= LastReadAt.Value)
            return Result.Success(); // không lùi

        LastReadMessageId = messageId;
        LastReadAt = messageSentAt;

        return Result.Success();
    }

    public Result SetMuted(bool muted)
    {
        IsMuted = muted;

        return Result.Success();
    }

    public Result SetPinned(bool pinned)
    {
        IsPinned = pinned;

        return Result.Success();
    }
        public void Hide()
    {
        IsHidden = true;
        HiddenAt = DateTime.UtcNow;
    }

    public void Unhide()
    {
        IsHidden = false;
        HiddenAt = null;
    }
    internal Result Leave()
    {
        if (!IsActive)
            return Result.Failure(ChatErrors.NotMember);

        IsActive = false;
        LeftAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Vào lại nhóm: reset JoinedAt và trạng thái đọc, quay về vai trò Member.
    /// </summary>
    internal Result Rejoin()
    {
        if (IsActive)
            return Result.Failure(ChatErrors.AlreadyMember);

        IsActive = true;
        LeftAt = null;
        IsHidden = false;
        HiddenAt = null;
        JoinedAt = DateTime.UtcNow;
        Role = ConversationMemberRole.Member;
        LastReadAt = null;
        LastReadMessageId = null;

        return Result.Success();
    }
}