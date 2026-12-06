using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks;

public sealed class TaskAssignmentNotificationHandler :
    INotificationHandler<TaskUnassignedEvent>,
    INotificationHandler<TaskCompletedEvent>,
    INotificationHandler<TaskSubmittedForReviewEvent>,
    INotificationHandler<TaskReopenedEvent>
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
            // S9: bỏ nhánh TASK_COMPLETED (IsApproved=false); mọi task sang Done đều đi qua cổng Review -> phát TASK_APPROVED
            if (!notification.IsApproved)
                return;

            // Chỉ gửi TASK_APPROVED cho các Assignee đang active của công việc (trừ người duyệt)
            var recipients = await _taskRecipientResolver.ResolveActiveAssigneesAsync(
                notification.TaskId,
                notification.ActorUserId,
                cancellationToken);

            if (recipients.Count == 0)
                return;

            await _notificationService.SendToUsersAsync(
                "Phê duyệt hoàn thành công việc",
                $"Công việc '{notification.TaskTitle}' đã được phê duyệt hoàn thành.",
                NotificationType.Task,
                NotificationPriority.Normal,
                notification.ActorUserId,
                recipients,
                notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: "TASK_APPROVED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify task completion for {TaskId}", notification.TaskId);
        }
    }

    public async Task Handle(
        TaskSubmittedForReviewEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var managerUserId = await _taskRecipientResolver.ResolveProjectManagerUserIdAsync(
                notification.TaskId,
                notification.SubmittedByUserId,
                cancellationToken);

            if (!managerUserId.HasValue || managerUserId.Value == Guid.Empty)
                return;

            var deduplicationKey = $"TASK:{notification.TaskId}:SUBMIT_REVIEW:{notification.ReviewCycleId}";

            await _notificationService.SendToUsersAsync(
                "Công việc chờ kiểm duyệt",
                $"Công việc '{notification.TaskTitle}' đã được gửi sang bước Kiểm duyệt (Review) và đang chờ bạn phê duyệt.",
                NotificationType.Task,
                NotificationPriority.High,
                notification.SubmittedByUserId,
                new[] { managerUserId.Value },
                notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: "TASK_SUBMITTED_FOR_REVIEW",
                deduplicationKey: deduplicationKey,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify submit review for {TaskId}", notification.TaskId);
        }
    }

    public async Task Handle(
        TaskReopenedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var recipients = await _taskRecipientResolver.ResolveActiveAssigneesAsync(
                notification.TaskId,
                notification.ReopenedByUserId,
                cancellationToken);

            if (recipients.Count == 0)
                return;

            await _notificationService.SendToUsersAsync(
                "Công việc đã được mở lại",
                $"Công việc '{notification.TaskTitle}' đã được mở lại (Reopen) và chuyển về Đang thực hiện.",
                NotificationType.Task,
                NotificationPriority.High,
                notification.ReopenedByUserId,
                recipients,
                notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: "TASK_REOPENED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify task reopen for {TaskId}", notification.TaskId);
        }
    }
}
