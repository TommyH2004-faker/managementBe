using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskCommentEvent;

public sealed class TaskCommentAddedEventHandler : INotificationHandler<TaskCommentAddedEvent>
{
    private const int NotificationPreviewLength = 100;

    private readonly INotificationService _notificationService;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ITaskAssignmentRepository _taskAssignmentRepository;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly ITaskNotificationRecipientResolver _taskRecipients;
    private readonly ILogger<TaskCommentAddedEventHandler> _logger;

    public TaskCommentAddedEventHandler(
        INotificationService notificationService,
        ITaskItemRepository taskItemRepository,
        ITaskAssignmentRepository taskAssignmentRepository,
        IEmployeeProfileRepository employeeProfileRepository,
        ITaskNotificationRecipientResolver taskRecipients,
        ILogger<TaskCommentAddedEventHandler> logger)
    {
        _notificationService = notificationService;
        _taskItemRepository = taskItemRepository;
        _taskAssignmentRepository = taskAssignmentRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _taskRecipients = taskRecipients;
        _logger = logger;
    }

    public async Task Handle(TaskCommentAddedEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            var task = await _taskItemRepository.GetByIdAsync(notification.TaskId, cancellationToken);
            var taskTitle = task?.Title ?? "công việc";

            var preview = notification.Content.Trim();
            if (preview.Length > NotificationPreviewLength)
            {
                preview = preview[..NotificationPreviewLength] + "…";
            }

            var mentionedEmpIds = notification.MentionedEmployeeIds
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToList();

            var mentionedUserIds = new HashSet<Guid>();

            // 1. Gửi thông báo Mention cho người được tag
            if (mentionedEmpIds.Count > 0)
            {
                foreach (var empId in mentionedEmpIds)
                {
                    var profile = await _employeeProfileRepository.GetByIdAsync(empId, cancellationToken)
                        ?? await _employeeProfileRepository.GetByUserIdAsync(empId, cancellationToken);
                    if (profile is not null && profile.IsActive && profile.UserId != Guid.Empty)
                    {
                        mentionedUserIds.Add(profile.UserId);
                    }
                    else
                    {
                        mentionedUserIds.Add(empId);
                    }
                }

                await _notificationService.SendToUsersAsync(
                    title: "Bạn được nhắc đến trong bình luận",
                    content: $"Đã nhắc đến bạn trong task '{taskTitle}': \"{preview}\"",
                    type: NotificationType.Mention,
                    priority: NotificationPriority.High,
                    senderUserId: notification.AuthorUserId,
                    recipientUserIds: mentionedUserIds,
                    taskId: notification.TaskId,
                    projectId: notification.ProjectId,
                    boardId: notification.BoardId,
                    notificationCode: "TASK_MENTIONED",
                    cancellationToken: cancellationToken);
            }

            // Reply được xử lý bởi TaskCommentReplyAddedEventHandler để chỉ
            // thông báo cho tác giả comment được trả lời.
            if (task is not null && !notification.ParentCommentId.HasValue)
            {
                var otherUserIds = new HashSet<Guid>(
                    await _taskRecipients.ResolveAsync(
                        notification.TaskId,
                        notification.AuthorUserId,
                        cancellationToken));

                // Loại trừ những người đã nhận thông báo Mention ở trên để tránh thông báo trùng
                foreach (var mentionedUserId in mentionedUserIds)
                {
                    otherUserIds.Remove(mentionedUserId);
                }

                if (otherUserIds.Count > 0)
                {
                    await _notificationService.SendToUsersAsync(
                        title: "Bình luận mới trên task",
                        content: $"Bình luận mới trên task '{taskTitle}': \"{preview}\"",
                        type: NotificationType.Comment,
                        priority: NotificationPriority.Normal,
                        senderUserId: notification.AuthorUserId,
                        recipientUserIds: otherUserIds,
                        taskId: notification.TaskId,
                        projectId: notification.ProjectId ?? task.ProjectId,
                        boardId: notification.BoardId ?? task.BoardId,
                        notificationCode: "TASK_COMMENTED",
                        cancellationToken: cancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send comment notifications for task {TaskId}", notification.TaskId);
        }
    }
}
