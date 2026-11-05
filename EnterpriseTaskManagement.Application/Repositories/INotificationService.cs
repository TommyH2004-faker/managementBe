using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface INotificationService
{
    Task SendToUsersAsync(
        string title,
        string content,
        NotificationType type,
        NotificationPriority priority,
        Guid senderUserId,
        IEnumerable<Guid> recipientUserIds,
        Guid? taskId = null,
        Guid? conversationId = null,
        Guid? messageId = null,
        Guid? projectId = null,
        Guid? boardId = null,
        string? notificationCode = null,
        string? deduplicationKey = null,
        bool excludeSender = true,
        CancellationToken cancellationToken = default);

    Task SendToEmployeesAsync(
        string title,
        string content,
        NotificationType type,
        NotificationPriority priority,
        Guid senderUserId,
        IEnumerable<Guid> recipientEmployeeIds,
        Guid? taskId = null,
        Guid? conversationId = null,
        Guid? messageId = null,
        Guid? projectId = null,
        Guid? boardId = null,
        string? notificationCode = null,
        string? deduplicationKey = null,
        bool excludeSender = true,
        CancellationToken cancellationToken = default);
}
