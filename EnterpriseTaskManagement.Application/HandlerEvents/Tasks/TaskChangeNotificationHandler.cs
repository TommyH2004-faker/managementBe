using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks;

public sealed class TaskChangeNotificationHandler :
    INotificationHandler<TaskCreatedEvent>,
    INotificationHandler<TaskUpdatedEvent>,
    INotificationHandler<TaskDeletedEvent>,
    INotificationHandler<TasksBulkImportedEvent>
{
    private readonly INotificationService _notifications;
    private readonly IProjectNotificationRecipientResolver _projectRecipients;
    private readonly ITaskNotificationRecipientResolver _taskRecipients;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly ILogger<TaskChangeNotificationHandler> _logger;

    public TaskChangeNotificationHandler(
        INotificationService notifications,
        IProjectNotificationRecipientResolver projectRecipients,
        ITaskNotificationRecipientResolver taskRecipients,
        IEmployeeProfileRepository employeeProfileRepository,
        ILogger<TaskChangeNotificationHandler> logger)
    {
        _notifications = notifications;
        _projectRecipients = projectRecipients;
        _taskRecipients = taskRecipients;
        _employeeProfileRepository = employeeProfileRepository;
        _logger = logger;
    }

    public Task Handle(TaskCreatedEvent notification, CancellationToken cancellationToken)
        => SendCreatedAsync(notification, cancellationToken);

    public Task Handle(TaskUpdatedEvent notification, CancellationToken cancellationToken)
    {
        var isHighPriority =
            (notification.FieldChanges?.Any(c =>
                c.Field.Contains("hạn chót", StringComparison.OrdinalIgnoreCase) ||
                c.Field.Contains("độ ưu tiên", StringComparison.OrdinalIgnoreCase)) ?? false) ||
            notification.ChangedFields.Any(f =>
                f.Contains("hạn chót", StringComparison.OrdinalIgnoreCase) ||
                f.Contains("độ ưu tiên", StringComparison.OrdinalIgnoreCase));

        var content = BuildUpdateContent(notification);
        return SendAsync(
            notification,
            "Task đã được cập nhật",
            content,
            NotificationType.Task,
            isHighPriority ? NotificationPriority.High : NotificationPriority.Normal,
            cancellationToken);
    }

    public Task Handle(TaskDeletedEvent notification, CancellationToken cancellationToken)
        => SendAsync(
            notification,
            "Task đã bị xóa",
            $"Task '{notification.TaskTitle}' đã bị xóa khỏi dự án.",
            NotificationType.Task,
            NotificationPriority.High,
            cancellationToken,
            notification.RecipientUserIds);

    public async Task Handle(TasksBulkImportedEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            if (notification.TotalImportedCount <= 0)
                return;

            // 1. Gửi đúng MỘT thông báo gộp cho từng Assignee được gán trong batch import
            foreach (var (assigneeUserId, count) in notification.AssignedTaskCountByUserId)
            {
                if (assigneeUserId == Guid.Empty || assigneeUserId == notification.ActorUserId || count <= 0)
                    continue;

                await _notifications.SendToEmployeesAsync(
                    "Phân công công việc từ Import",
                    $"Bạn được giao {count} công việc mới từ import trong dự án '{notification.ProjectName}'.",
                    NotificationType.Assignment,
                    NotificationPriority.High,
                    notification.ActorUserId,
                    new[] { assigneeUserId },
                    projectId: notification.ProjectId,
                    boardId: notification.BoardId,
                    notificationCode: "TASK_IMPORTED",
                    cancellationToken: cancellationToken);
            }

            // 2. Gửi một thông báo tổng hợp cho PM nếu người import khác PM
            if (notification.ProjectManagerId != Guid.Empty &&
                notification.ProjectManagerId != notification.ActorUserId &&
                !notification.AssignedTaskCountByUserId.ContainsKey(notification.ProjectManagerId))
            {
                await _notifications.SendToEmployeesAsync(
                    "Import công việc hàng loạt",
                    $"Dự án '{notification.ProjectName}' vừa được import thêm {notification.TotalImportedCount} công việc mới.",
                    NotificationType.Task,
                    NotificationPriority.Normal,
                    notification.ActorUserId,
                    new[] { notification.ProjectManagerId },
                    projectId: notification.ProjectId,
                    boardId: notification.BoardId,
                    notificationCode: "TASK_IMPORTED",
                    cancellationToken: cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send bulk import notifications for project {ProjectId}", notification.ProjectId);
        }
    }

    private async Task SendCreatedAsync(
        TaskCreatedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var recipients = new HashSet<Guid>(
                await _projectRecipients.ResolveActiveMembersAsync(
                    notification.ProjectId,
                    notification.ActorUserId,
                    cancellationToken));

            // Loại trừ những người được giao task ngay lúc tạo vì họ đã nhận thông báo TASK_ASSIGNED riêng
            if (notification.AssigneeEmployeeIds is { Count: > 0 })
            {
                foreach (var empId in notification.AssigneeEmployeeIds.Where(id => id != Guid.Empty).Distinct())
                {
                    recipients.Remove(empId);
                    var profile = await _employeeProfileRepository.GetByIdAsync(empId, cancellationToken)
                        ?? await _employeeProfileRepository.GetByUserIdAsync(empId, cancellationToken);
                    if (profile is not null && profile.UserId != Guid.Empty)
                    {
                        recipients.Remove(profile.UserId);
                    }
                }
            }

            if (recipients.Count == 0)
                return;

            await _notifications.SendToUsersAsync(
                "Task mới được tạo",
                $"Task '{notification.TaskTitle}' đã được tạo trong dự án.",
                NotificationType.Task,
                NotificationPriority.Normal,
                notification.ActorUserId,
                recipients,
                notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: notification.NotificationCode,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify task creation for {TaskId}", notification.TaskId);
        }
    }

    private async Task SendAsync(
        ITaskChangeEvent notification,
        string title,
        string content,
        NotificationType type,
        NotificationPriority priority,
        CancellationToken cancellationToken,
        IReadOnlyCollection<Guid>? explicitRecipients = null)
    {
        try
        {
            var recipients = explicitRecipients
                ?? await _taskRecipients.ResolveAsync(
                    notification.TaskId,
                    notification.ActorUserId,
                    cancellationToken);

            var boardId = notification switch
            {
                TaskUpdatedEvent value => value.BoardId,
                TaskDeletedEvent value => value.BoardId,
                _ => (Guid?)null
            };

            await _notifications.SendToUsersAsync(
                title,
                content,
                type,
                priority,
                notification.ActorUserId,
                recipients,
                notification.TaskId,
                projectId: notification.ProjectId,
                boardId: boardId,
                notificationCode: notification.NotificationCode,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify task change {Code} for {TaskId}",
                notification.NotificationCode, notification.TaskId);
        }
    }

    private static string BuildUpdateContent(TaskUpdatedEvent notification)
    {
        if (notification.FieldChanges is { Count: > 0 })
        {
            var details = string.Join("; ", notification.FieldChanges.Select(c => $"{c.Field}: {c.OldValue} → {c.NewValue}"));
            return $"Task '{notification.TaskTitle}' đã được cập nhật ({details}).";
        }

        var changes = string.IsNullOrWhiteSpace(notification.Changes)
            ? string.Join(", ", notification.ChangedFields)
            : notification.Changes;
        return $"Task '{notification.TaskTitle}' đã được cập nhật: {changes}.";
    }
}
