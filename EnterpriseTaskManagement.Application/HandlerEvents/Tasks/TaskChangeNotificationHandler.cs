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
    INotificationHandler<TasksBulkImportedEvent>,
    INotificationHandler<TaskChecklistItemToggledEvent>,
    INotificationHandler<TaskAttachmentAddedEvent>
{
    private readonly INotificationService _notifications;
    private readonly IProjectNotificationRecipientResolver _projectRecipients;
    private readonly ITaskNotificationRecipientResolver _taskRecipients;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly ILogger<TaskChangeNotificationHandler> _logger;
    private readonly IProjectRepository? _projectRepository;

    public TaskChangeNotificationHandler(
        INotificationService notifications,
        IProjectNotificationRecipientResolver projectRecipients,
        ITaskNotificationRecipientResolver taskRecipients,
        IEmployeeProfileRepository employeeProfileRepository,
        ILogger<TaskChangeNotificationHandler> logger,
        IProjectRepository? projectRepository = null)
    {
        _notifications = notifications;
        _projectRecipients = projectRecipients;
        _taskRecipients = taskRecipients;
        _employeeProfileRepository = employeeProfileRepository;
        _logger = logger;
        _projectRepository = projectRepository;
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
            "Công việc đã được cập nhật",
            content,
            NotificationType.Task,
            isHighPriority ? NotificationPriority.High : NotificationPriority.Normal,
            cancellationToken);
    }

    public Task Handle(TaskDeletedEvent notification, CancellationToken cancellationToken)
        => SendAsync(
            notification,
            "Công việc đã bị xóa",
            $"Công việc '{notification.TaskTitle}' đã bị xóa khỏi dự án.",
            NotificationType.Task,
            NotificationPriority.High,
            cancellationToken,
            notification.RecipientUserIds);

    public Task Handle(TaskChecklistItemToggledEvent notification, CancellationToken cancellationToken)
    {
        var title = notification.IsCompleted
            ? "Hoàn thành mục checklist"
            : "Bỏ hoàn thành mục checklist";
        var content = notification.IsCompleted
            ? $"Mục '{notification.ItemContent}' trong công việc '{notification.TaskTitle}' đã được đánh dấu hoàn thành."
            : $"Mục '{notification.ItemContent}' trong công việc '{notification.TaskTitle}' đã được bỏ đánh dấu hoàn thành.";

        return SendAsync(
            notification,
            title,
            content,
            NotificationType.Task,
            NotificationPriority.Normal,
            cancellationToken);
    }

    public Task Handle(TaskAttachmentAddedEvent notification, CancellationToken cancellationToken)
        => SendAsync(
            notification,
            "Tệp đính kèm mới",
            $"Đã đính kèm tệp '{notification.FileName}' vào công việc '{notification.TaskTitle}'.",
            NotificationType.Task,
            NotificationPriority.Normal,
            cancellationToken);

    public async Task Handle(TasksBulkImportedEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            if (notification.TotalImportedCount <= 0)
                return;

            // S13: Import 7 cột chỉ tạo task chưa giao; gửi đúng 1 thông báo tổng hợp cho PM nếu người import khác PM
            if (notification.ProjectManagerId != Guid.Empty &&
                notification.ProjectManagerId != notification.ActorUserId)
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
            // Không broadcast TASK_CREATED cho toàn bộ thành viên dự án:
            // chỉ gửi cho Quản lý dự án (PM) nếu người tạo không phải PM và PM chưa nhận TASK_ASSIGNED.
            var recipients = new HashSet<Guid>();

            if (_projectRepository is not null)
            {
                var project = await _projectRepository.GetByIdAsync(notification.ProjectId, cancellationToken);
                if (project is null || project.IsDeleted || project.ManagerId == Guid.Empty)
                    return;

                var managerProfile = await _employeeProfileRepository.GetByIdAsync(project.ManagerId, cancellationToken)
                    ?? await _employeeProfileRepository.GetByUserIdAsync(project.ManagerId, cancellationToken);

                var managerUserId = managerProfile is not null && managerProfile.IsActive && managerProfile.UserId != Guid.Empty
                    ? managerProfile.UserId
                    : project.ManagerId;

                if (managerUserId != Guid.Empty && managerUserId != notification.ActorUserId)
                {
                    recipients.Add(managerUserId);
                }
            }
            else
            {
                // Fallback tương thích test cũ không truyền IProjectRepository
                foreach (var id in await _projectRecipients.ResolveActiveMembersAsync(
                             notification.ProjectId,
                             notification.ActorUserId,
                             cancellationToken))
                {
                    recipients.Add(id);
                }
            }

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

            recipients.Remove(notification.ActorUserId);

            if (recipients.Count == 0)
                return;

            await _notifications.SendToUsersAsync(
                "Công việc mới được tạo",
                $"Công việc '{notification.TaskTitle}' đã được tạo trong dự án.",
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

            if (recipients.Count == 0)
                return;

            var boardId = notification switch
            {
                TaskUpdatedEvent value => value.BoardId,
                TaskDeletedEvent value => value.BoardId,
                TaskChecklistItemToggledEvent value => value.BoardId,
                TaskAttachmentAddedEvent value => value.BoardId,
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
            return $"Công việc '{notification.TaskTitle}' đã được cập nhật ({details}).";
        }

        var changes = string.IsNullOrWhiteSpace(notification.Changes)
            ? string.Join(", ", notification.ChangedFields)
            : notification.Changes;
        return $"Công việc '{notification.TaskTitle}' đã được cập nhật: {changes}.";
    }
}
