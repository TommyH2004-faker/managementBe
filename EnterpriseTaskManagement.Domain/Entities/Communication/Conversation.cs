
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Cuộc hội thoại (Aggregate Root).
/// Kế thừa AuditableEntity: đã có CreatedAt/By, UpdatedAt/By, IsDeleted/DeletedAt/DeletedBy (soft delete).
/// IsArchived là "lưu trữ" của chat, tách biệt với soft delete của hệ thống.
/// Mọi thay đổi thành viên đi qua aggregate này. Tin nhắn KHÔNG nằm trong aggregate.
///
/// Vai trò: Owner (người tạo) > Administrator > Member.
/// Direct: đúng 2 Member, không có Owner/Administrator, không thêm/xóa/rời.
/// </summary>
public sealed class Conversation : AggregateRoot
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 1000;

    /// <summary>Số thành viên active tối đa của một cuộc hội thoại nhiều người.</summary>
    public const int MaxActiveMembers = 200;

    private readonly List<ConversationMember> _members = new();

    private Conversation()
    {
    }

    private Conversation(
        string name,
        ConversationType conversationType,
        Guid createdBy,
        Guid? projectId,
        Guid? departmentId,
        string? directKey)
    {
        Name = name;
        ConversationType = conversationType;
        CreatedBy = createdBy; // CreatedBy (Guid?) kế thừa từ AuditableEntity
        ProjectId = projectId;
        DepartmentId = departmentId;
        DirectKey = directKey;
        LastActivityAt = DateTime.UtcNow;
        IsArchived = false;
    }

    /// <summary>Tên nhóm. Direct để rỗng (tên hiển thị = người còn lại).</summary>
    public string Name { get; private set; } = string.Empty;

    public ConversationType ConversationType { get; private set; }

    /// <summary>Bắt buộc khi ConversationType = Project. Chỉ đặt lúc tạo.</summary>
    public Guid? ProjectId { get; private set; }

    /// <summary>
    /// Bắt buộc khi ConversationType = Department. Chỉ là nhãn liên kết kênh phòng ban;
    /// thành viên vẫn do ConversationMember quyết định (không suy ra từ phòng ban).
    /// </summary>
    public Guid? DepartmentId { get; private set; }

    /// <summary>Khóa chống trùng cho Direct: "{minUserId}_{maxUserId}". Loại khác = null.</summary>
    public string? DirectKey { get; private set; }

    public string? Description { get; private set; }

    public string? AvatarUrl { get; private set; }

    /// <summary>Tin nhắn mới nhất (cho sidebar). Không đặt FK để tránh vòng tham chiếu.</summary>
    public Guid? LastMessageId { get; private set; }

    public DateTime LastActivityAt { get; private set; }

    public bool IsArchived { get; private set; }

    public bool IsDirect => ConversationType == ConversationType.Direct;

    public IReadOnlyCollection<ConversationMember> Members
        => _members.AsReadOnly();

    // ------------------------------------------------------------------
    // Factory
    // ------------------------------------------------------------------

    /// <summary>Tạo chat 1-1: đúng 2 thành viên, cả hai là Member.</summary>
    public static Result<Conversation> CreateDirect(
        Guid creatorUserId,
        Guid targetUserId)
    {
        if (creatorUserId == Guid.Empty || targetUserId == Guid.Empty)
            return Result.Failure<Conversation>(ChatErrors.InvalidUser);

        if (creatorUserId == targetUserId)
            return Result.Failure<Conversation>(ChatErrors.CannotChatWithSelf);

        var conversation = new Conversation(
            string.Empty,
            ConversationType.Direct,
            creatorUserId,
            projectId: null,
            departmentId: null,
            directKey: BuildDirectKey(creatorUserId, targetUserId));

        var first = conversation.AddMemberInternal(
            creatorUserId, ConversationMemberRole.Member, creatorUserId);
        if (first.IsFailure)
            return Result.Failure<Conversation>(first.Error);

        var second = conversation.AddMemberInternal(
            targetUserId, ConversationMemberRole.Member, creatorUserId);
        if (second.IsFailure)
            return Result.Failure<Conversation>(second.Error);

        return Result.Success(conversation);
    }

    /// <summary>Group thường (không gắn Project/Department). Người tạo là Owner.</summary>
    public static Result<Conversation> CreateGroup(
        string name,
        Guid creatorUserId,
        IEnumerable<Guid> memberUserIds)
        => CreateMultiParty(
            name, ConversationType.Group, creatorUserId, memberUserIds,
            projectId: null, departmentId: null);

    /// <summary>Chat theo Project. Có thể có nhiều chat cho cùng một project (ví dụ Core Team, Management).</summary>
    public static Result<Conversation> CreateProjectChat(
        string name,
        Guid creatorUserId,
        IEnumerable<Guid> memberUserIds,
        Guid projectId)
    {
        if (projectId == Guid.Empty)
            return Result.Failure<Conversation>(ChatErrors.InvalidScope);

        return CreateMultiParty(
            name, ConversationType.Project, creatorUserId, memberUserIds,
            projectId, departmentId: null);
    }

    /// <summary>Kênh theo Department (thành viên vẫn được chọn tường minh).</summary>
    public static Result<Conversation> CreateDepartmentChat(
        string name,
        Guid creatorUserId,
        IEnumerable<Guid> memberUserIds,
        Guid departmentId)
    {
        if (departmentId == Guid.Empty)
            return Result.Failure<Conversation>(ChatErrors.InvalidScope);

        return CreateMultiParty(
            name, ConversationType.Department, creatorUserId, memberUserIds,
            projectId: null, departmentId);
    }

    private static Result<Conversation> CreateMultiParty(
        string name,
        ConversationType type,
        Guid creatorUserId,
        IEnumerable<Guid> memberUserIds,
        Guid? projectId,
        Guid? departmentId)
    {
        if (creatorUserId == Guid.Empty)
            return Result.Failure<Conversation>(ChatErrors.InvalidUser);

        var trimmedName = name?.Trim() ?? string.Empty;

        if (trimmedName.Length == 0 || trimmedName.Length > NameMaxLength)
            return Result.Failure<Conversation>(ChatErrors.InvalidName);

        var others = (memberUserIds ?? Enumerable.Empty<Guid>())
            .Where(x => x != creatorUserId)
            .Distinct()
            .ToList();

        if (others.Count == 0 || others.Any(x => x == Guid.Empty))
            return Result.Failure<Conversation>(ChatErrors.InvalidMembers);

        if (others.Count + 1 > MaxActiveMembers)
            return Result.Failure<Conversation>(ChatErrors.TooManyMembers);

        var conversation = new Conversation(
            trimmedName, type, creatorUserId, projectId, departmentId, directKey: null);

        // Người tạo luôn là Owner (không phụ thuộc body từ frontend).
        var owner = conversation.AddMemberInternal(
            creatorUserId, ConversationMemberRole.Owner, creatorUserId);
        if (owner.IsFailure)
            return Result.Failure<Conversation>(owner.Error);

        foreach (var userId in others)
        {
            var added = conversation.AddMemberInternal(
                userId, ConversationMemberRole.Member, creatorUserId);
            if (added.IsFailure)
                return Result.Failure<Conversation>(added.Error);
        }

        return Result.Success(conversation);
    }

    /// <summary>DirectKey không phụ thuộc thứ tự (A-B == B-A).</summary>
    public static string BuildDirectKey(Guid userA, Guid userB)
    {
        var a = userA.ToString("N");
        var b = userB.ToString("N");

        return string.CompareOrdinal(a, b) <= 0
            ? $"{a}_{b}"
            : $"{b}_{a}";
    }

    // ------------------------------------------------------------------
    // Truy vấn quyền (cần Include Members)
    // ------------------------------------------------------------------

    public bool IsActiveMember(Guid userId)
        => _members.Any(x => x.UserId == userId && x.IsActive);

    /// <summary>Owner hoặc Administrator đang active.</summary>
    public bool IsManager(Guid userId)
        => _members.Any(x => x.UserId == userId && x.IsActive && x.IsManager);

    public bool IsOwner(Guid userId)
        => _members.Any(x =>
            x.UserId == userId &&
            x.IsActive &&
            x.Role == ConversationMemberRole.Owner);

    // ------------------------------------------------------------------
    // Quản lý thành viên (cần Include Members)
    // ------------------------------------------------------------------

    /// <summary>
    /// Thêm thành viên. Owner/Administrator được thêm. Người từng rời sẽ Rejoin (không tạo dòng mới).
    /// </summary>
    public Result AddMember(Guid actorUserId, Guid userId)
    {
        if (userId == Guid.Empty)
            return Result.Failure(ChatErrors.InvalidUser);

        if (IsDirect)
            return Result.Failure(ChatErrors.NotApplicableToDirect);

        if (IsArchived)
            return Result.Failure(ChatErrors.ConversationArchived);

        if (!IsManager(actorUserId))
            return Result.Failure(ChatErrors.NotManager);

        var existing = _members.FirstOrDefault(x => x.UserId == userId);

        if (existing is { IsActive: true })
            return Result.Failure(ChatErrors.AlreadyMember);

        if (_members.Count(x => x.IsActive) >= MaxActiveMembers)
            return Result.Failure(ChatErrors.TooManyMembers);

        if (existing is not null)
            return existing.Rejoin();

        return AddMemberInternal(
            userId, ConversationMemberRole.Member, actorUserId);
    }

    /// <summary>
    /// Xóa thành viên. Owner xóa được Administrator/Member; Administrator chỉ xóa được Member;
    /// không ai xóa được Owner. Tự xóa mình = Leave.
    /// </summary>
    public Result RemoveMember(Guid actorUserId, Guid targetUserId)
    {
        if (IsDirect)
            return Result.Failure(ChatErrors.NotApplicableToDirect);

        if (actorUserId == targetUserId)
            return Leave(actorUserId);

        if (!IsManager(actorUserId))
            return Result.Failure(ChatErrors.NotManager);

        var target = FindActiveMember(targetUserId);
        if (target is null)
            return Result.Failure(ChatErrors.MemberNotFound);

        if (target.Role == ConversationMemberRole.Owner)
            return Result.Failure(ChatErrors.CannotModifyOwner);

        var actorIsOwner = IsOwner(actorUserId);
        if (!actorIsOwner && target.Role == ConversationMemberRole.Administrator)
            return Result.Failure(ChatErrors.InsufficientRole);

        return target.Leave();
    }

    /// <summary>
    /// Rời nhóm. Nếu Owner rời: tự chuyển Owner cho Administrator vào sớm nhất
    /// (không có thì Member vào sớm nhất); không còn ai thì archive.
    /// </summary>
    public Result Leave(Guid userId)
    {
        if (IsDirect)
            return Result.Failure(ChatErrors.NotApplicableToDirect);

        var member = FindActiveMember(userId);
        if (member is null)
            return Result.Failure(ChatErrors.NotMember);

        var wasOwner = member.Role == ConversationMemberRole.Owner;

        var result = member.Leave();
        if (result.IsFailure)
            return result;

        if (wasOwner)
            EnsureHasOwner();

        return Result.Success();
    }

    /// <summary>
    /// Đổi vai trò Administrator/Member (chỉ Owner). Đổi Owner phải dùng TransferOwnership.
    /// </summary>
    public Result ChangeMemberRole(
        Guid actorUserId,
        Guid targetUserId,
        ConversationMemberRole role)
    {
        if (IsDirect)
            return Result.Failure(ChatErrors.NotApplicableToDirect);

        if (!IsOwner(actorUserId))
            return Result.Failure(ChatErrors.OnlyOwner);

        if (role == ConversationMemberRole.Owner)
            return Result.Failure(ChatErrors.InvalidRole);

        var target = FindActiveMember(targetUserId);
        if (target is null)
            return Result.Failure(ChatErrors.MemberNotFound);

        if (target.Role == ConversationMemberRole.Owner)
            return Result.Failure(ChatErrors.CannotModifyOwner);

        return target.ChangeRole(role);
    }

    /// <summary>Owner chuyển quyền cho thành viên khác; Owner cũ thành Administrator.</summary>
    public Result TransferOwnership(Guid actorUserId, Guid newOwnerUserId)
    {
        if (IsDirect)
            return Result.Failure(ChatErrors.NotApplicableToDirect);

        if (!IsOwner(actorUserId))
            return Result.Failure(ChatErrors.OnlyOwner);

        if (actorUserId == newOwnerUserId)
            return Result.Failure(ChatErrors.InvalidUser);

        var newOwner = FindActiveMember(newOwnerUserId);
        if (newOwner is null)
            return Result.Failure(ChatErrors.MemberNotFound);

        var oldOwner = FindActiveMember(actorUserId)!;

        newOwner.ChangeRole(ConversationMemberRole.Owner);
        oldOwner.ChangeRole(ConversationMemberRole.Administrator);

        return Result.Success();
    }

    // ------------------------------------------------------------------
    // Thông tin nhóm
    // ------------------------------------------------------------------

    public Result Rename(Guid actorUserId, string name)
    {
        if (IsDirect)
            return Result.Failure(ChatErrors.NotApplicableToDirect);

        if (!IsManager(actorUserId))
            return Result.Failure(ChatErrors.NotManager);

        var trimmed = name?.Trim() ?? string.Empty;

        if (trimmed.Length == 0 || trimmed.Length > NameMaxLength)
            return Result.Failure(ChatErrors.InvalidName);

        Name = trimmed;

        return Result.Success();
    }

    public Result UpdateInfo(
        Guid actorUserId,
        string? description,
        string? avatarUrl)
    {
        if (IsDirect)
            return Result.Failure(ChatErrors.NotApplicableToDirect);

        if (!IsManager(actorUserId))
            return Result.Failure(ChatErrors.NotManager);

        if (description is not null)
        {
            var desc = description.Trim();

            if (desc.Length > DescriptionMaxLength)
                return Result.Failure(ChatErrors.DescriptionTooLong);

            Description = string.IsNullOrEmpty(desc) ? null : desc;
        }

        if (avatarUrl is not null)
        {
            AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim();
        }

        return Result.Success();
    }

    /// <summary>Lưu trữ cuộc hội thoại (chỉ Owner).</summary>
    public Result Archive(Guid actorUserId)
    {
        if (IsDirect)
            return Result.Failure(ChatErrors.NotApplicableToDirect);

        if (!IsOwner(actorUserId))
            return Result.Failure(ChatErrors.OnlyOwner);

        IsArchived = true;

        return Result.Success();
    }

    public Result Unarchive(Guid actorUserId)
    {
        if (IsDirect)
            return Result.Failure(ChatErrors.NotApplicableToDirect);

        if (!IsOwner(actorUserId))
            return Result.Failure(ChatErrors.OnlyOwner);

        IsArchived = false;

        return Result.Success();
    }

    // ------------------------------------------------------------------
    // Message
    // ------------------------------------------------------------------

    /// <summary>
    /// Ghi nhận tin mới nhất. Gọi sau khi tạo Message, trước SaveChanges.
    /// Cố ý KHÔNG gọi Raise() ở đây để không tăng Version ở đường gửi tin (xem ghi chú concurrency trong tài liệu).
    /// </summary>
    public void RecordMessage(Guid messageId, DateTime sentAt)
    {
        if (sentAt < LastActivityAt)
            return;

        LastMessageId = messageId;
        LastActivityAt = sentAt;
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private Result AddMemberInternal(
        Guid userId,
        ConversationMemberRole role,
        Guid invitedBy)
    {
        var result = ConversationMember.Create(Id, userId, role, invitedBy);

        if (result.IsFailure)
            return Result.Failure(result.Error);

        _members.Add(result.Value);

        return Result.Success();
    }

    private ConversationMember? FindActiveMember(Guid userId)
        => _members.FirstOrDefault(x => x.UserId == userId && x.IsActive);

    private void EnsureHasOwner()
    {
        var active = _members.Where(x => x.IsActive).ToList();

        if (active.Count == 0)
        {
            IsArchived = true;
            return;
        }

        if (active.Any(x => x.Role == ConversationMemberRole.Owner))
            return;

        var next =
            active
                .Where(x => x.Role == ConversationMemberRole.Administrator)
                .OrderBy(x => x.JoinedAt)
                .FirstOrDefault()
            ?? active.OrderBy(x => x.JoinedAt).First();

        next.ChangeRole(ConversationMemberRole.Owner);
    }
}