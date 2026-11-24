using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks;

public sealed class TaskAssignmentNotificationHandler :
    INotificationHandler<TaskUnassignedEvent>,
    INotificationHandler<TaskCompletedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly ITaskNotificationRecipientResolver _taskRecipientResolver;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly ILogger<TaskAssignmentNotificationHandler> _logger;

    public TaskAssignmentNotificationHandler(
        INotificationService notificationService,
        ITaskNotificationRecipientResolver taskRecipientResolver,
        ITaskItemRepository taskItemRepository,
        IProjectRepository projectRepository,
        ILogger<TaskAssignmentNotificationHandler> logger)
    {
        _notificationService = notificationService;
        _taskRecipientResolver = taskRecipientResolver;
        _taskItemRepository = taskItemRepository;
        _projectRepository = projectRepository;
        _logger = logger;
    }

    public async Task Handle(
        TaskUnassignedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            if (notification.NotifyOwnersOnly)
            {
                var task = await _taskItemRepository.GetByIdAsync(notification.TaskId, cancellationToken);
                var project = await _projectRepository.GetByIdAsync(notification.ProjectId, cancellationToken);

                var owners = new HashSet<Guid>();
                if (task is not null && task.ReporterId != Guid.Empty)
                    owners.Add(task.ReporterId);
                if (project is not null && project.ManagerId != Guid.Empty)
                    owners.Add(project.ManagerId);

                if (notification.RemovedMemberUserId.HasValue)
                    owners.Remove(notification.RemovedMemberUserId.Value);

                if (owners.Count == 0)
                    return;

                await _notificationService.SendToEmployeesAsync(
                    "Công việc bị hủy phân công do gỡ thành viên",
                    $"Công việc '{notification.TaskTitle}' đã được tự động hủy phân công do thành viên bị gỡ khỏi dự án.",
                    NotificationType.Assignment,
                    NotificationPriority.Normal,
                    notification.ActorUserId,
                    owners,
                    notification.TaskId,
                    projectId: notification.ProjectId,
                    boardId: notification.BoardId,
                    notificationCode: "TASK_UNASSIGNED",
                    deduplicationKey: NotificationDeduplication.BuildUserActionKey(
                        "TASK_UNASSIGNED",
                        notification.TaskId,
                        $"owner:{notification.RemovedMemberUserId}"),
                    cancellationToken: cancellationToken);
                return;
            }

            if (notification.RemovedAssigneeEmployeeIds is null ||
                notification.RemovedAssigneeEmployeeIds.Count == 0)
            {
                return;
            }

            await _notificationService.SendToEmployeesAsync(
                "Gỡ phân công công việc",
                $"Bạn đã được gỡ khỏi task '{notification.TaskTitle}'.",
                NotificationType.Assignment,
                NotificationPriority.Normal,
                notification.ActorUserId,
                notification.RemovedAssigneeEmployeeIds,
                notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: "TASK_UNASSIGNED",
                deduplicationKey: NotificationDeduplication.BuildUserActionKey(
                    "TASK_UNASSIGNED",
                    notification.TaskId,
                    string.Join(",", notification.RemovedAssigneeEmployeeIds.OrderBy(x => x))),
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify task unassignment for {TaskId}", notification.TaskId);
        }
    }

    public async Task Handle(
        TaskCompletedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var recipients = await _taskRecipientResolver.ResolveAsync(
                notification.TaskId,
                notification.ActorUserId,
                cancellationToken);

            if (recipients.Count == 0)
                return;

            var title = notification.IsApproved ? "Phê duyệt hoàn thành công việc" : "Task đã hoàn thành";
            var content = notification.IsApproved
                ? $"Công việc '{notification.TaskTitle}' đã được phê duyệt hoàn thành."
                : $"Task '{notification.TaskTitle}' đã được đánh dấu hoàn thành.";
            var code = notification.IsApproved ? "TASK_APPROVED" : "TASK_COMPLETED";

            await _notificationService.SendToUsersAsync(
                title,
                content,
                NotificationType.Task,
                NotificationPriority.Normal,
                notification.ActorUserId,
                recipients,
                notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: code,
                deduplicationKey: NotificationDeduplication.BuildUserActionKey(code, notification.TaskId, $"{notification.IsApproved}:{notification.ActorUserId}"),
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify task completion for {TaskId}", notification.TaskId);
        }
    }
}
