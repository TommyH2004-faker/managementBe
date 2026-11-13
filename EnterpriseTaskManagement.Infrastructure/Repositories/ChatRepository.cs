using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Features.Chat.Commands.UploadAttachment;
using EnterpriseTaskManagement.Application.Features.ConversationChat.Queries.GetMessageQuery;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class ChatRepository : IChatRepository
{
    private readonly ApplicationDbContext _db;

    public ChatRepository(ApplicationDbContext db) => _db = db;

    public async Task<Dictionary<Guid, DateTime?>> GetUserLastSeenAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
            return new Dictionary<Guid, DateTime?>();

        var ids = userIds.Distinct().ToList();

        return await _db.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                LastActiveAt = u.LastSeenAt ?? u.LastLoginAt
            })
            .ToDictionaryAsync(x => x.Id, x => x.LastActiveAt, cancellationToken);
    }

    public async Task<List<ConversationListItem>> ListConversationsAsync(Guid userId, string? search, string? scope, CancellationToken cancellationToken)
    {
        var mode = (scope ?? "active").Trim().ToLowerInvariant();

        var query = from member in _db.ConversationMembers.AsNoTracking()
                    join conversation in _db.Conversations.AsNoTracking()
                        on member.ConversationId equals conversation.Id
                    where member.UserId == userId
                        && member.IsActive
                        && !conversation.IsDeleted
                    select new { member, conversation };

        query = mode switch
        {
            // Lưu trữ cá nhân: chỉ mình tôi ẩn, nhóm vẫn hoạt động
            "archived" => query.Where(x => x.member.IsHidden && !x.conversation.IsArchived),
            // Nhóm đã giải tán: chỉ Owner thấy để khôi phục
            "dissolved" => query.Where(x => x.conversation.IsArchived && x.member.Role == ConversationMemberRole.Owner),
            _ => query.Where(x => !x.member.IsHidden && !x.conversation.IsArchived)
        };

        var rows = await query
            .OrderByDescending(x => x.member.IsPinned)
            .ThenByDescending(x => x.conversation.LastActivityAt)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return new List<ConversationListItem>();

        var conversationIds = rows.Select(x => x.conversation.Id).ToList();

        // Tin cuối
        var lastIds = rows
            .Where(x => x.conversation.LastMessageId != null)
            .Select(x => x.conversation.LastMessageId!.Value)
            .ToList();

        var lastMessages = (await _db.Messages.AsNoTracking()
                .Where(x => lastIds.Contains(x.Id))
                .Select(x => new LastMessageItem(x.Id, x.SenderId, x.DeletedAt == null ? x.Content : null, x.SentAt, x.DeletedAt != null))
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.Id);

        // Chưa đọc (bỏ tin hệ thống)
        var unreadMap = (await (from message in _db.Messages.AsNoTracking()
                                join member in _db.ConversationMembers.AsNoTracking()
                                    on message.ConversationId equals member.ConversationId
                                where member.UserId == userId
                                    && conversationIds.Contains(message.ConversationId)
                                    && message.SentAt > (member.LastReadAt ?? member.JoinedAt)
                                    && message.SenderId != userId
                                    && message.DeletedAt == null
                                    && message.MessageType != MessageType.System
                                group message by message.ConversationId into g
                                select new { ConversationId = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.ConversationId, x => x.Count);

        // Số thành viên
        var memberCountMap = (await _db.ConversationMembers.AsNoTracking()
                .Where(x => conversationIds.Contains(x.ConversationId) && x.IsActive)
                .GroupBy(x => x.ConversationId)
                .Select(g => new { ConversationId = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.ConversationId, x => x.Count);

        // Tên người còn lại của chat riêng
        var directIds = rows
            .Where(x => x.conversation.ConversationType == ConversationType.Direct)
            .Select(x => x.conversation.Id)
            .ToList();

        var otherInfoMap = new Dictionary<Guid, (string Name, Guid UserId, DateTime? LastLoginAt)>();
        if (directIds.Count > 0)
        {
            var others = await (from member in _db.ConversationMembers.AsNoTracking()
                                join user in _db.Users.AsNoTracking()
                                    on member.UserId equals user.Id
                                join employeeProfile in _db.EmployeeProfiles.AsNoTracking()
                                    on user.Id equals employeeProfile.UserId into employeeProfiles
                                from employeeProfile in employeeProfiles.DefaultIfEmpty()
                                where directIds.Contains(member.ConversationId)
                                    && member.UserId != userId
                                    && member.IsActive
                                select new
                                {
                                    member.ConversationId,
                                    member.UserId,
                                    LastActiveAt = user.LastSeenAt ?? user.LastLoginAt,
                                    Name = employeeProfile != null
                                        && employeeProfile.FullName != null
                                        && employeeProfile.FullName.Trim() != ""
                                            ? employeeProfile.FullName
                                            : ((user.FirstName ?? "") + " " + (user.LastName ?? "")).Trim()
                                })
                .ToListAsync(cancellationToken);

            foreach (var group in others.GroupBy(x => x.ConversationId))
            {
                var first = group.First();
                otherInfoMap[group.Key] = (first.Name, first.UserId, first.LastActiveAt);
            }
        }

        var result = new List<ConversationListItem>(rows.Count);
        foreach (var row in rows)
        {
            var conversation = row.conversation;
            var isDirect = conversation.ConversationType == ConversationType.Direct;
            var name = conversation.Name;
            Guid? otherUserId = null;
            DateTime? otherUserLastLogin = null;

            if (isDirect && otherInfoMap.TryGetValue(conversation.Id, out var otherInfo))
            {
                name = otherInfo.Name ?? conversation.Name;
                otherUserId = otherInfo.UserId;
                otherUserLastLogin = otherInfo.LastLoginAt;
            }

            if (!string.IsNullOrWhiteSpace(search) &&
                (name ?? string.Empty).IndexOf(search.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            LastMessageItem? last = null;
            if (conversation.LastMessageId is Guid lastId && lastMessages.TryGetValue(lastId, out var found))
                last = found;

            result.Add(new ConversationListItem(
                conversation.Id,
                name ?? string.Empty,
                (int)conversation.ConversationType,
                conversation.ProjectId,
                conversation.DepartmentId,
                conversation.AvatarUrl,
                conversation.LastActivityAt,
                row.member.IsPinned,
                row.member.IsMuted,
                memberCountMap.GetValueOrDefault(conversation.Id),
                unreadMap.GetValueOrDefault(conversation.Id),
                last,
                otherUserId,
                otherUserLastLogin));
        }

        return result;
    }

    /// <summary>Bỏ ẩn mọi thành viên đang ẩn hội thoại (khi có tin mới). Trả về danh sách user vừa được bỏ ẩn.</summary>
    public async Task<List<Guid>> UnhideMembersAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var hidden = await _db.ConversationMembers
            .Where(x => x.ConversationId == conversationId && x.IsActive && x.IsHidden)
            .ToListAsync(cancellationToken);

        foreach (var member in hidden)
            member.Unhide();

        return hidden.Select(x => x.UserId).ToList();
    }

    public Task<Conversation?> GetConversationAsync(Guid conversationId, bool tracking, CancellationToken cancellationToken)
        => (tracking ? _db.Conversations : _db.Conversations.AsNoTracking())
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == conversationId, cancellationToken);

    public Task<Conversation?> GetDirectAsync(string directKey, bool tracking, CancellationToken cancellationToken)
        => (tracking ? _db.Conversations : _db.Conversations.AsNoTracking())
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.DirectKey == directKey, cancellationToken);

    public Task<string?> GetOtherMemberNameAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken)
        => (from member in _db.ConversationMembers.AsNoTracking()
            join user in _db.Users.AsNoTracking()
                on member.UserId equals user.Id
            join employeeProfile in _db.EmployeeProfiles.AsNoTracking()
                on user.Id equals employeeProfile.UserId into employeeProfiles
            from employeeProfile in employeeProfiles.DefaultIfEmpty()
            where member.ConversationId == conversationId
                && member.UserId != userId
                && member.IsActive
            select employeeProfile != null && employeeProfile.FullName != null && employeeProfile.FullName.Trim() != "" ? employeeProfile.FullName : ((user.FirstName ?? "") + " " + (user.LastName ?? "")).Trim())
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> IsActiveUserAsync(Guid userId, CancellationToken cancellationToken)
        => _db.Users.AsNoTracking().AnyAsync(x => x.Id == userId && x.Status == UserStatus.Active, cancellationToken);

    public Task<bool> IsActiveMemberAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken)
        => _db.ConversationMembers.AsNoTracking().AnyAsync(x => x.ConversationId == conversationId && x.UserId == userId && x.IsActive, cancellationToken);

    public Task<ConversationMember?> GetMemberAsync(Guid conversationId, Guid userId, bool tracking, CancellationToken cancellationToken)
        => (tracking ? _db.ConversationMembers : _db.ConversationMembers.AsNoTracking())
            .FirstOrDefaultAsync(x => x.ConversationId == conversationId && x.UserId == userId, cancellationToken);

    public Task<List<Guid>> GetActiveMemberIdsAsync(Guid conversationId, CancellationToken cancellationToken)
        => _db.ConversationMembers.AsNoTracking().Where(x => x.ConversationId == conversationId && x.IsActive).Select(x => x.UserId).ToListAsync(cancellationToken);

            public async Task<List<MessageListItem>> GetMessagesAsync(
        Guid conversationId,
        Guid userId,
        DateTime? before,
        int limit,
        CancellationToken cancellationToken)
    {
        // 1. Chỉ thành viên đang hoạt động mới đọc được
        var member = await _db.ConversationMembers
            .AsNoTracking()
            .Where(x =>
                x.ConversationId == conversationId &&
                x.UserId == userId &&
                x.IsActive)
            .Select(x => new { x.JoinedAt })   // bỏ ClearedAt nếu chưa có tính năng xoá đoạn chat
            .FirstOrDefaultAsync(cancellationToken);

        if (member is null)
            return [];

        var joinedAt = member.JoinedAt;

        // 2. Lấy tin nhắn
        var query = _db.Messages
            .AsNoTracking()
            .Where(x =>
                x.ConversationId == conversationId &&
                x.SentAt >= joinedAt);

       
        if (before.HasValue)
            query = query.Where(x => x.SentAt < before.Value);

        var messages = await query
            .OrderByDescending(x => x.SentAt)
            .Take(Math.Clamp(limit, 1, 100))
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
            return [];

        var messageIds = messages.Select(x => x.Id).ToList();

        // 3. Tin được trả lời (có thể nằm ngoài trang hiện tại)
        var replyIds = messages
            .Where(x => x.ReplyToMessageId.HasValue)
            .Select(x => x.ReplyToMessageId!.Value)
            .Distinct()
            .ToList();

        var replies = replyIds.Count == 0
            ? new Dictionary<Guid, Message>()
            : await _db.Messages
                .AsNoTracking()
                .Where(x => replyIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, cancellationToken);

        // 4. Reactions
        var reactionRows = await _db.MessageReactions
            .AsNoTracking()
            .Where(x => messageIds.Contains(x.MessageId))
            .Select(x => new
            {
                x.MessageId,
                Item = new MessageReactionItem(x.UserId, (int)x.ReactionType, x.ReactedAt)
            })
            .ToListAsync(cancellationToken);

        var reactionsByMessage = reactionRows
            .GroupBy(x => x.MessageId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<MessageReactionItem>)g.Select(r => r.Item).ToList());

        // 5. Tệp đính kèm
        var attachmentRows = await _db.Set<MessageAttachment>()
            .AsNoTracking()
            .Where(a =>
                a.MessageId != null &&
                messageIds.Contains(a.MessageId.Value) &&
                !a.IsDeleted)
            .Select(a => new
            {
                MessageId = a.MessageId!.Value,
                Item = new AttachmentItem(
                    a.Id, a.OriginalFileName, a.ContentType, a.FileSize, a.Width, a.Height)
            })
            .ToListAsync(cancellationToken);

        var attachmentsByMessage = attachmentRows
            .GroupBy(x => x.MessageId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Item).ToList());

        // 6. Người được tag
        var mentionRows = await _db.Set<MessageMention>()
            .AsNoTracking()
            .Where(m => messageIds.Contains(m.MessageId))
            .Select(m => new { m.MessageId, m.MentionedUserId })
            .ToListAsync(cancellationToken);

        // 7. Tra tên một lần cho mọi người liên quan
        var userIds = messages.Select(x => x.SenderId)
            .Concat(replies.Values.Select(x => x.SenderId))
            .Concat(mentionRows.Select(x => x.MentionedUserId))
            .Distinct()
            .ToList();

        var names = await GetUserNamesAsync(userIds, cancellationToken);

        string? NameOf(Guid id) => names.TryGetValue(id, out var name) ? name : null;

        // 8. Ghép kết quả, trả theo thứ tự cũ -> mới
        return messages
            .OrderBy(x => x.SentAt)
            .Select(x =>
            {
                ReplyPreviewItem? reply = null;

                if (x.ReplyToMessageId.HasValue &&
                    replies.TryGetValue(x.ReplyToMessageId.Value, out var original))
                {
                    reply = new ReplyPreviewItem(
                        original.Id,
                        original.SenderId,
                        original.IsDeleted ? null : original.Content,
                        original.IsDeleted)
                    {
                        SenderName = original.SenderId == userId
                            ? "Bạn"
                            : NameOf(original.SenderId)
                    };
                }

                return new MessageListItem(
                    x.Id,
                    x.SenderId,
                    x.IsDeleted ? null : x.Content,
                    (int)x.MessageType,
                    x.ClientMessageId,
                    x.ReplyToMessageId,
                    x.SentAt,
                    x.EditedAt,
                    x.IsDeleted,
                    reply,
                    reactionsByMessage.TryGetValue(x.Id, out var reactionList)
                        ? reactionList
                        : Array.Empty<MessageReactionItem>())
                {
                    SenderName = NameOf(x.SenderId),
                    Attachments = x.IsDeleted
                        ? Array.Empty<AttachmentItem>()
                        : attachmentsByMessage.TryGetValue(x.Id, out var files)
                            ? files
                            : Array.Empty<AttachmentItem>(),
                    Mentions = mentionRows
                        .Where(m => m.MessageId == x.Id)
                        .Select(m => new MentionItem(m.MentionedUserId, NameOf(m.MentionedUserId)))
                        .ToList()
                };
            })
            .ToList();
    }

    public Task<Message?> GetMessageAsync(Guid messageId, bool tracking, CancellationToken cancellationToken)
        => (tracking ? _db.Messages : _db.Messages.AsNoTracking()).FirstOrDefaultAsync(x => x.Id == messageId, cancellationToken);

    public Task<Message?> GetMessageByClientIdAsync(Guid conversationId, Guid senderId, Guid clientMessageId, CancellationToken cancellationToken)
        => _db.Messages.AsNoTracking().FirstOrDefaultAsync(x => x.ConversationId == conversationId && x.SenderId == senderId && x.ClientMessageId == clientMessageId, cancellationToken);

    public Task<bool> ReplyExistsInConversationAsync(Guid conversationId, Guid messageId, CancellationToken cancellationToken)
        => _db.Messages.AsNoTracking().AnyAsync(x => x.Id == messageId && x.ConversationId == conversationId, cancellationToken);

    public async Task<List<EmployeeSearchItem>> SearchEmployeesAsync(
        Guid currentUserId,
        string? search,
        Guid? departmentId,
        CancellationToken cancellationToken)
    {
        var query = from user in _db.Users.AsNoTracking()
                    join employeeProfile in _db.EmployeeProfiles.AsNoTracking()
                        on user.Id equals employeeProfile.UserId into employeeProfiles
                    from employeeProfile in employeeProfiles.DefaultIfEmpty()
                    where user.Status == UserStatus.Active
                        && user.Id != currentUserId
                        && (employeeProfile == null || employeeProfile.IsActive)
                        && (!departmentId.HasValue
                            || (employeeProfile != null
                                && employeeProfile.DepartmentId == departmentId.Value))
                    select new { user, employeeProfile };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim().ToLower();

            query = query.Where(x =>
                (x.user.FirstName + " " + x.user.LastName).ToLower().Contains(value)
                || x.user.Username.Value.ToLower().Contains(value)
                || (x.employeeProfile != null
                    && (x.employeeProfile.FullName.ToLower().Contains(value)
                        || x.employeeProfile.EmployeeCode.ToLower().Contains(value))));
        }

        return await query
            .OrderBy(x => x.employeeProfile == null
                ? x.user.FirstName + " " + x.user.LastName
                : x.employeeProfile.FullName)
            .Take(100)
            .Select(x => new EmployeeSearchItem(
                x.user.Id,
                x.employeeProfile == null
                    ? x.user.FirstName + " " + x.user.LastName
                    : x.employeeProfile.FullName,
                x.user.Username.Value,
                x.user.AvatarUrl,
                x.employeeProfile == null ? null : x.employeeProfile.DepartmentId,
                x.employeeProfile == null
                    ? null
                    : _db.Departments
                        .Where(department => department.Id == x.employeeProfile.DepartmentId)
                        .Select(department => department.Name)
                        .FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

    public async Task AddConversationAsync(Conversation conversation, CancellationToken cancellationToken) => await _db.Conversations.AddAsync(conversation, cancellationToken);
    public Task AddMemberAsync(ConversationMember member, CancellationToken cancellationToken) { _db.Entry(member).State = EntityState.Added; return Task.CompletedTask; }
    public async Task AddMessageAsync(Message message, CancellationToken cancellationToken) => await _db.Messages.AddAsync(message, cancellationToken);

    public async Task<MessageReaction?> GetReactionAsync(
        Guid messageId,
        Guid userId,
        bool tracking,
        CancellationToken cancellationToken)
    {
        IQueryable<MessageReaction> query = _db.MessageReactions;

        if (!tracking)
            query = query.AsNoTracking();

        return await query.FirstOrDefaultAsync(
            x =>
                x.MessageId == messageId &&
                x.UserId == userId,
            cancellationToken);
    }

    public async Task AddReactionAsync(
        MessageReaction reaction,
        CancellationToken cancellationToken)
    {
        await _db.MessageReactions.AddAsync(
            reaction,
            cancellationToken);
    }
    public Task RemoveReactionAsync(
        MessageReaction reaction,
        CancellationToken cancellationToken)
    {
        _db.MessageReactions.Remove(reaction);

        return Task.CompletedTask;
    }
    public async Task<List<MessageReaction>> GetMessageReactionsAsync(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        return await _db.MessageReactions
            .AsNoTracking()
            .Where(reaction => reaction.MessageId == messageId)
            .OrderBy(reaction => reaction.ReactedAt)
            .ToListAsync(cancellationToken);
    }
        public Task AddAttachmentAsync(
        MessageAttachment attachment,
        CancellationToken cancellationToken)
    {
        _db.Set<MessageAttachment>().Add(attachment);
        return Task.CompletedTask;
    }

    public Task<MessageAttachment?> GetAttachmentAsync(
        Guid id,
        bool tracking,
        CancellationToken cancellationToken)
    {
        var query = _db.Set<MessageAttachment>().AsQueryable();
        if (!tracking) query = query.AsNoTracking();

        return query.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<List<MessageAttachment>> GetAttachmentsAsync(
        IReadOnlyCollection<Guid> ids,
        bool tracking,
        CancellationToken cancellationToken)
    {
        var query = _db.Set<MessageAttachment>().AsQueryable();
        if (!tracking) query = query.AsNoTracking();

        return query.Where(x => ids.Contains(x.Id)).ToListAsync(cancellationToken);
    }
        public Task AddMentionAsync(
        MessageMention mention,
        CancellationToken cancellationToken)
    {
        _db.Set<MessageMention>().Add(mention);
        return Task.CompletedTask;
    }

    
    public async Task<Dictionary<Guid, string>> GetUserNamesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
            return new Dictionary<Guid, string>();

        var ids = userIds.Distinct().ToList();

        var rows = await (
            from user in _db.Users.AsNoTracking()
            join employeeProfile in _db.EmployeeProfiles.AsNoTracking()
                on user.Id equals employeeProfile.UserId into employeeProfiles
            from employeeProfile in employeeProfiles.DefaultIfEmpty()
            where ids.Contains(user.Id)
            select new
            {
                user.Id,
                Name = employeeProfile != null
                    && employeeProfile.FullName != null
                    && employeeProfile.FullName.Trim() != ""
                        ? employeeProfile.FullName
                        : ((user.FirstName ?? "") + " " + (user.LastName ?? "")).Trim()
            })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => x.Id)
            .ToDictionary(
                group => group.Key,
                group => string.IsNullOrWhiteSpace(group.First().Name)
                    ? "Thành viên"
                    : group.First().Name.Trim());
    }
}