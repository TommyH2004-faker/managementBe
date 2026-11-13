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
    INotificationHandler<TaskPriorityChangedEvent>,
    INotificationHandler<TaskDueDateChangedEvent>,
    INotificationHandler<TaskAttachmentChangedEvent>,
    INotificationHandler<TaskChecklistChangedEvent>,
    INotificationHandler<TaskLabelChangedEvent>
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
        => SendAsync(notification, "Task đã được cập nhật", BuildUpdateContent(notification),
            NotificationType.Task, NotificationPriority.Normal, cancellationToken);

    public Task Handle(TaskDeletedEvent notification, CancellationToken cancellationToken)
        => SendAsync(notification, "Task đã bị xóa",
            $"Task '{notification.TaskTitle}' đã bị xóa khỏi dự án.",
            NotificationType.Task, NotificationPriority.High, cancellationToken,
            notification.RecipientUserIds);

    public Task Handle(TaskPriorityChangedEvent notification, CancellationToken cancellationToken)
        => SendAsync(notification, "Độ ưu tiên task đã thay đổi",
            $"Độ ưu tiên task '{notification.TaskTitle}' đã đổi từ {notification.OldPriority} sang {notification.NewPriority}.",
            NotificationType.Task, NotificationPriority.Normal, cancellationToken);

    public Task Handle(TaskDueDateChangedEvent notification, CancellationToken cancellationToken)
        => SendAsync(notification, "Hạn task đã thay đổi",
            $"Hạn task '{notification.TaskTitle}' đã đổi từ {FormatDate(notification.OldDueDate)} sang {FormatDate(notification.NewDueDate)}.",
            NotificationType.Deadline, NotificationPriority.High, cancellationToken);

    public Task Handle(TaskAttachmentChangedEvent notification, CancellationToken cancellationToken)
        => SendAsync(notification, notification.Deleted ? "Tệp đính kèm đã bị xóa" : "Tệp đính kèm mới",
            notification.Deleted
                ? $"Tệp '{notification.FileName}' của task '{notification.TaskTitle}' đã bị xóa."
                : $"Tệp '{notification.FileName}' đã được thêm vào task '{notification.TaskTitle}'.",
            NotificationType.Task, NotificationPriority.Normal, cancellationToken);

    public Task Handle(TaskChecklistChangedEvent notification, CancellationToken cancellationToken)
        => SendAsync(notification, "Checklist task đã thay đổi",
            $"Checklist '{notification.ChecklistTitle}' của task '{notification.TaskTitle}' đã {notification.Action}.",
            NotificationType.Task, NotificationPriority.Normal, cancellationToken);

    public Task Handle(TaskLabelChangedEvent notification, CancellationToken cancellationToken)
        => SendAsync(notification, notification.Removed ? "Nhãn task đã bị gỡ" : "Nhãn mới trên task",
            notification.Removed
                ? $"Nhãn '{notification.LabelName}' đã bị gỡ khỏi task '{notification.TaskTitle}'."
                : $"Nhãn '{notification.LabelName}' đã được gắn vào task '{notification.TaskTitle}'.",
            NotificationType.Task, NotificationPriority.Low, cancellationToken);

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
                TaskPriorityChangedEvent value => value.BoardId,
                TaskDueDateChangedEvent value => value.BoardId,
                TaskAttachmentChangedEvent value => value.BoardId,
                TaskChecklistChangedEvent value => value.BoardId,
                TaskLabelChangedEvent value => value.BoardId,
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
        var changes = string.IsNullOrWhiteSpace(notification.Changes)
            ? string.Join(", ", notification.ChangedFields)
            : notification.Changes;
        return $"Task '{notification.TaskTitle}' đã được cập nhật: {changes}.";
    }

    private static string FormatDate(DateTime? date)
        => date?.ToString("dd/MM/yyyy") ?? "chưa đặt";
}
