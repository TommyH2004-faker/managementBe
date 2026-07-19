
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;


namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Thành viên của cuộc hội thoại.
/// </summary>
public sealed class ConversationMember : BaseEntity
{
    private ConversationMember()
    {
    }

    private ConversationMember(
        Guid conversationId,
        Guid employeeId,
        ConversationMemberRole role,
        Guid invitedBy)
    {
        ConversationId = conversationId;

        EmployeeId = employeeId;

        Role = role;

        InvitedBy = invitedBy;

        JoinedAt = DateTime.UtcNow;

        IsMuted = false;

        IsPinned = false;

        IsActive = true;
    }

    /// <summary>
    /// Cuộc hội thoại.
    /// </summary>
    public Guid ConversationId { get; private set; }

    /// <summary>
    /// Nhân viên tham gia.
    /// </summary>
    public Guid EmployeeId { get; private set; }
    public EmployeeProfile Employee { get; private set; } = default!;
    /// <summary>
    /// Vai trò.
    /// </summary>
    public ConversationMemberRole Role { get; private set; }

    /// <summary>
    /// Người mời.
    /// </summary>
    public Guid InvitedBy { get; private set; }
    public Conversation Conversation { get; private set; } = default!;
    /// <summary>
    /// Thời điểm tham gia.
    /// </summary>
    public DateTime JoinedAt { get; private set; }

    /// <summary>
    /// Rời nhóm lúc.
    /// </summary>
    public DateTime? LeftAt { get; private set; }

    /// <summary>
    /// Tắt thông báo.
    /// </summary>
    public bool IsMuted { get; private set; }
    /// <summary>
    /// Thời điểm đọc cuối cùng.
    /// </summary>
    public DateTime? LastReadAt { get; private set; }
    /// <summary>
    /// Tin nhắn đọc cuối cùng.
    /// </summary>
    public Guid? LastReadMessageId { get; private set; }




    /// <summary>
    /// Ghim cuộc hội thoại.
    /// </summary>
    public bool IsPinned { get; private set; }

    /// <summary>
    /// Còn trong cuộc hội thoại.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<ConversationMember> Create(
        Guid conversationId,
        Guid employeeId,
        ConversationMemberRole role,
        Guid invitedBy)
    {
        if (conversationId == Guid.Empty)
            return Result.Failure<ConversationMember>(
                CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<ConversationMember>(
                CommonErrors.Validation);

        if (invitedBy == Guid.Empty)
            return Result.Failure<ConversationMember>(
                CommonErrors.Validation);

        return Result.Success(
            new ConversationMember(
                conversationId,
                employeeId,
                role,
                invitedBy));
    }

    /// <summary>
    /// Thay đổi vai trò.
    /// </summary>
    public Result ChangeRole(
        ConversationMemberRole role)
    {
        Role = role;

        return Result.Success();
    }
    /// <summary>
    ///     Cập nhật tin nhắn đọc cuối cùng.
    /// </summary>
    /// <param name="messageId"></param>
    /// <returns></returns>
    public Result UpdateLastRead(Guid messageId)
    {
        LastReadMessageId = messageId;
        LastReadAt = DateTime.UtcNow;

        return Result.Success();
    }
    /// <summary>
    /// Tắt/Bật thông báo.
    /// </summary>
    public Result SetMuted(bool muted)
    {
        IsMuted = muted;

        return Result.Success();
    }

    /// <summary>
    /// Ghim/Bỏ ghim.
    /// </summary>
    public Result SetPinned(bool pinned)
    {
        IsPinned = pinned;

        return Result.Success();
    }

    /// <summary>
    /// Rời cuộc hội thoại.
    /// </summary>
    public Result Leave()
    {
        IsActive = false;

        LeftAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Tham gia lại.
    /// </summary>
    public Result Rejoin()
    {
        IsActive = true;

        LeftAt = null;

        return Result.Success();
    }
}