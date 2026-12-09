using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Notification;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class NotificationRepository : INotificationRepository
{
    private readonly ApplicationDbContext _db;

    public NotificationRepository(ApplicationDbContext db) => _db = db;

    public async Task AddAsync(
        Notification notification,
        CancellationToken cancellationToken)
        => await _db.Notifications.AddAsync(notification, cancellationToken);

    public async Task<bool> ExistsByDeduplicationKeyAsync(
        string deduplicationKey,
        CancellationToken cancellationToken = default)
        => !string.IsNullOrWhiteSpace(deduplicationKey) &&
           await _db.Notifications
               .AsNoTracking()
               .AnyAsync(x => x.DeduplicationKey == deduplicationKey, cancellationToken);

    // Thông báo của đúng tài khoản: đã phát hành, chưa xóa, chưa lưu trữ
    private IQueryable<NotificationRecipient> OwnedBy(Guid userId)
        => _db.NotificationRecipients.Where(r =>
            r.UserId == userId
            && r.Notification.Status == NotificationStatus.Published
            && !r.IsDeleted
            && !r.IsArchived);

    private static IQueryable<NotificationRecipient> ByKind(
        IQueryable<NotificationRecipient> query,
        string kind)
        => kind == "mention"
            ? query.Where(r => r.Notification.Type == NotificationType.Mention)
            : query.Where(r => r.Notification.Type != NotificationType.Mention);

    public async Task<NotificationPage> GetPageAsync(
        Guid userId,
        string kind,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = ByKind(OwnedBy(userId).AsNoTracking(), kind);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.Notification.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new NotificationDto(
                r.Notification.Id,
                r.Notification.Type.ToString(),
                r.Notification.Title,
                r.Notification.Content,
                r.Notification.ConversationId,
                r.Notification.MessageId,
                r.Notification.TaskId,
                _db.EmployeeProfiles
                    .Where(e => e.UserId == r.Notification.CreatedBy)
                    .Select(e => e.FullName)
                    .FirstOrDefault(),
                r.Notification.CreatedAt,
                r.IsRead,
                r.Notification.ProjectId,
                r.Notification.BoardId,
                r.Notification.NotificationCode))
            .ToListAsync(cancellationToken);

        return new NotificationPage(items, total);
    }

    public async Task<UnreadCountDto> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var unread = OwnedBy(userId).AsNoTracking().Where(r => !r.IsRead);

        var mention = await unread.CountAsync(
            r => r.Notification.Type == NotificationType.Mention,
            cancellationToken);

        var general = await unread.CountAsync(
            r => r.Notification.Type != NotificationType.Mention,
            cancellationToken);

        return new UnreadCountDto(general, mention);
    }

    public async Task<List<NotificationRecipient>> GetUnreadRecipientsForUpdateAsync(
        Guid userId,
        Guid? notificationId,
        string? kind,
        CancellationToken cancellationToken)
    {
        var query = OwnedBy(userId).Where(r => !r.IsRead);

        if (notificationId.HasValue)
            query = query.Where(r => r.NotificationId == notificationId.Value);

        if (kind is not null)
            query = ByKind(query, kind);

        return await query.ToListAsync(cancellationToken);
    }
    
public async Task<SystemNotificationPage> GetSystemPageAsync(
    string kind,
    int page,
    int pageSize,
    CancellationToken cancellationToken)
{
    var query = _db.Notifications
        .AsNoTracking()
        .AsQueryable();

    // Giữ hai nhóm thông báo: general và mention.
    query = string.Equals(
        kind,
        "mention",
        StringComparison.OrdinalIgnoreCase)
            ? query.Where(n => n.Type == NotificationType.Mention)
            : query.Where(n => n.Type != NotificationType.Mention);

    var total = await query.CountAsync(cancellationToken);

    var items = await query
        .OrderByDescending(n => n.CreatedAt)
        .ThenByDescending(n => n.Id)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(n => new SystemNotificationDto(
            n.Id,
            n.Type.ToString(),
            n.Title,
            n.Content,
            n.Priority.ToString(),
            n.Status.ToString(),
            n.CreatedBy,
            _db.EmployeeProfiles
                .Where(e => e.UserId == n.CreatedBy)
                .Select(e => e.FullName)
                .FirstOrDefault(),
            n.CreatedAt,
            n.TaskId,
            n.ConversationId,
            n.MessageId,
            n.Recipients
                .Select(r => new SystemNotificationRecipientDto(
                    r.UserId,
                    r.IsRead,
                    r.ReadAt,
                    r.DeliveredAt,
                    r.IsArchived,
                    r.IsDeleted))
                .ToList()))
        .ToListAsync(cancellationToken);

    return new SystemNotificationPage(items, total);
}

}