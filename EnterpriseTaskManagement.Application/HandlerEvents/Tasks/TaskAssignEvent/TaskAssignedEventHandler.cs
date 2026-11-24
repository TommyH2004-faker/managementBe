using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskAssignEvent;

public sealed class TaskAssignedEventHandler : INotificationHandler<TaskAssignedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<TaskAssignedEventHandler> _logger;

    public TaskAssignedEventHandler(
        INotificationService notificationService,
        ILogger<TaskAssignedEventHandler> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task Handle(TaskAssignedEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            if (notification.AssigneeEmployeeIds is null || notification.AssigneeEmployeeIds.Count == 0)
                return;

            await _notificationService.SendToEmployeesAsync(
                title: "Phân công công việc mới",
                content: $"Bạn đã được phân công vào task '{notification.TaskTitle}'.",
                type: NotificationType.Assignment,
                priority: NotificationPriority.High,
                senderUserId: notification.AssignedByUserId,
                recipientEmployeeIds: notification.AssigneeEmployeeIds,
                taskId: notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: "TASK_ASSIGNED",
                deduplicationKey: NotificationDeduplication.BuildUserActionKey(
                    "TASK_ASSIGNED",
                    notification.TaskId,
                    string.Join(",", notification.AssigneeEmployeeIds.OrderBy(x => x))),
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send assignment notification for task {TaskId}", notification.TaskId);
        }
    }
}
