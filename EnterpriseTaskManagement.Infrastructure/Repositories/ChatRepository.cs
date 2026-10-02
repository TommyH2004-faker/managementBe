using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class ChatRepository : IChatRepository
{
    private readonly ApplicationDbContext _db;

    public ChatRepository(ApplicationDbContext db) => _db = db;

    public async Task<List<ConversationListItem>> ListConversationsAsync(Guid userId, string? search, CancellationToken cancellationToken)
    {
        var query = from member in _db.ConversationMembers.AsNoTracking()
                    join conversation in _db.Conversations.AsNoTracking()
                        on member.ConversationId equals conversation.Id
                    where member.UserId == userId && member.IsActive && !conversation.IsArchived && !conversation.IsDeleted
                    select new { member, conversation };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim().ToLower();
            query = query.Where(x => x.conversation.Name.ToLower().Contains(value));
        }

        var rows = await query
            .OrderByDescending(x => x.member.IsPinned)
            .ThenByDescending(x => x.conversation.LastActivityAt)
            .ToListAsync(cancellationToken);

        var result = new List<ConversationListItem>(rows.Count);
        foreach (var row in rows)
        {
            var threshold = row.member.LastReadAt ?? row.member.JoinedAt;
            var last = await _db.Messages.AsNoTracking()
                .Where(x => x.Id == row.conversation.LastMessageId)
                .Select(x => new LastMessageItem(x.Id, x.SenderId, x.DeletedAt == null ? x.Content : null, x.SentAt, x.DeletedAt != null))
                .FirstOrDefaultAsync(cancellationToken);
            var unread = await _db.Messages.AsNoTracking().CountAsync(x =>
                x.ConversationId == row.conversation.Id && x.SentAt > threshold &&
                x.SenderId != userId && x.DeletedAt == null, cancellationToken);
            var memberCount = await _db.ConversationMembers.AsNoTracking().CountAsync(x => x.ConversationId == row.conversation.Id && x.IsActive, cancellationToken);
            result.Add(new ConversationListItem(row.conversation.Id, row.conversation.Name, (int)row.conversation.ConversationType,
                row.conversation.ProjectId, row.conversation.DepartmentId, row.conversation.AvatarUrl,
                row.conversation.LastActivityAt, row.member.IsPinned, row.member.IsMuted, memberCount, unread, last));
        }
        return result;
    }

    public Task<Conversation?> GetConversationAsync(Guid conversationId, bool tracking, CancellationToken cancellationToken)
        => (tracking ? _db.Conversations : _db.Conversations.AsNoTracking())
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == conversationId, cancellationToken);

    public Task<Conversation?> GetDirectAsync(string directKey, bool tracking, CancellationToken cancellationToken)
        => (tracking ? _db.Conversations : _db.Conversations.AsNoTracking())
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.DirectKey == directKey, cancellationToken);

    public Task<bool> IsActiveUserAsync(Guid userId, CancellationToken cancellationToken)
        => _db.Users.AsNoTracking().AnyAsync(x => x.Id == userId && x.Status == UserStatus.Active, cancellationToken);

    public Task<bool> IsActiveMemberAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken)
        => _db.ConversationMembers.AsNoTracking().AnyAsync(x => x.ConversationId == conversationId && x.UserId == userId && x.IsActive, cancellationToken);

    public Task<ConversationMember?> GetMemberAsync(Guid conversationId, Guid userId, bool tracking, CancellationToken cancellationToken)
        => (tracking ? _db.ConversationMembers : _db.ConversationMembers.AsNoTracking())
            .FirstOrDefaultAsync(x => x.ConversationId == conversationId && x.UserId == userId, cancellationToken);

    public Task<List<Guid>> GetActiveMemberIdsAsync(Guid conversationId, CancellationToken cancellationToken)
        => _db.ConversationMembers.AsNoTracking().Where(x => x.ConversationId == conversationId && x.IsActive).Select(x => x.UserId).ToListAsync(cancellationToken);

    public async Task<List<MessageListItem>> GetMessagesAsync(Guid conversationId, Guid userId, DateTime? before, int limit, CancellationToken cancellationToken)
    {
        var joinedAt = await _db.ConversationMembers.AsNoTracking().Where(x => x.ConversationId == conversationId && x.UserId == userId && x.IsActive).Select(x => (DateTime?)x.JoinedAt).FirstOrDefaultAsync(cancellationToken);
        if (!joinedAt.HasValue) return [];
        var query = _db.Messages.AsNoTracking().Where(x => x.ConversationId == conversationId && x.SentAt >= joinedAt.Value);
        if (before.HasValue) query = query.Where(x => x.SentAt < before.Value);
        var messages = await query.OrderByDescending(x => x.SentAt).Take(Math.Clamp(limit, 1, 100)).ToListAsync(cancellationToken);
        var replyIds = messages.Where(x => x.ReplyToMessageId.HasValue).Select(x => x.ReplyToMessageId!.Value).ToList();
        var replies = await _db.Messages.AsNoTracking().Where(x => replyIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, cancellationToken);
        return messages.OrderBy(x => x.SentAt).Select(x => new MessageListItem(x.Id, x.SenderId, x.IsDeleted ? null : x.Content, (int)x.MessageType, x.ClientMessageId, x.ReplyToMessageId, x.SentAt, x.EditedAt, x.IsDeleted,
            x.ReplyToMessageId.HasValue && replies.TryGetValue(x.ReplyToMessageId.Value, out var reply) ? new ReplyPreviewItem(reply.Id, reply.SenderId, reply.IsDeleted ? null : reply.Content, reply.IsDeleted) : null)).ToList();
    }

    public Task<Message?> GetMessageAsync(Guid messageId, bool tracking, CancellationToken cancellationToken)
        => (tracking ? _db.Messages : _db.Messages.AsNoTracking()).FirstOrDefaultAsync(x => x.Id == messageId, cancellationToken);

    public Task<Message?> GetMessageByClientIdAsync(Guid conversationId, Guid senderId, Guid clientMessageId, CancellationToken cancellationToken)
        => _db.Messages.AsNoTracking().FirstOrDefaultAsync(x => x.ConversationId == conversationId && x.SenderId == senderId && x.ClientMessageId == clientMessageId, cancellationToken);

    public Task<bool> ReplyExistsInConversationAsync(Guid conversationId, Guid messageId, CancellationToken cancellationToken)
        => _db.Messages.AsNoTracking().AnyAsync(x => x.Id == messageId && x.ConversationId == conversationId, cancellationToken);

    public async Task<List<EmployeeSearchItem>> SearchEmployeesAsync(Guid currentUserId, string? search, Guid? departmentId, CancellationToken cancellationToken)
    {
        var query = from employee in _db.EmployeeProfiles.AsNoTracking()
                    join user in _db.Users.AsNoTracking() on employee.UserId equals user.Id
                    join department in _db.Departments.AsNoTracking() on employee.DepartmentId equals department.Id into departments
                    from department in departments.DefaultIfEmpty()
                    where employee.IsActive && user.Status == UserStatus.Active && employee.UserId != currentUserId
                    select new { employee, user, department };
        if (departmentId.HasValue) query = query.Where(x => x.employee.DepartmentId == departmentId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim().ToLower();
            query = query.Where(x => x.employee.FullName.ToLower().Contains(value) || x.user.Username.Value.ToLower().Contains(value));
        }
        return await query.OrderBy(x => x.employee.FullName).Take(100).Select(x => new EmployeeSearchItem(x.employee.UserId, x.employee.FullName, x.user.Username.Value, x.user.AvatarUrl, x.employee.DepartmentId, x.department == null ? null : x.department.Name)).ToListAsync(cancellationToken);
    }

    public async Task AddConversationAsync(Conversation conversation, CancellationToken cancellationToken) => await _db.Conversations.AddAsync(conversation, cancellationToken);
    public async Task AddMessageAsync(Message message, CancellationToken cancellationToken) => await _db.Messages.AddAsync(message, cancellationToken);
}
