using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Entities.Notification;

namespace EnterpriseTaskManagement.Application.Repositories;
public interface INotificationRepository
{
    /// <summary>Key = Identity UserId, Value = EmployeeProfile.Id (chỉ nhân viên đang hoạt động).</summary>
 
    Task AddAsync(
        Notification notification,
        CancellationToken cancellationToken);

    Task<NotificationPage> GetPageAsync(
        Guid userId,
        string kind,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
    
    Task<SystemNotificationPage> GetSystemPageAsync(
        string kind,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<UnreadCountDto> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Recipient chưa đọc, có tracking, thuộc đúng người dùng.
    /// notificationId = null: lấy tất cả; kind = null: không lọc theo tab.
    /// </summary>
    Task<List<NotificationRecipient>> GetUnreadRecipientsForUpdateAsync(
        Guid userId,
        Guid? notificationId,
        string? kind,
        CancellationToken cancellationToken);

    Task<bool> ExistsByDeduplicationKeyAsync(
        string deduplicationKey,
        CancellationToken cancellationToken = default);
}