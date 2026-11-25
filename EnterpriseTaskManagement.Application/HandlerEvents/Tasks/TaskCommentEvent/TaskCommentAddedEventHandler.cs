using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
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
    private readonly IProjectNotificationRecipientResolver? _projectRecipients;

    public TaskCommentAddedEventHandler(
        INotificationService notificationService,
        ITaskItemRepository taskItemRepository,
        ITaskAssignmentRepository taskAssignmentRepository,
        IEmployeeProfileRepository employeeProfileRepository,
        ITaskNotificationRecipientResolver taskRecipients,
        ILogger<TaskCommentAddedEventHandler> logger,
        IProjectNotificationRecipientResolver? projectRecipients = null)
    {
        _notificationService = notificationService;
        _taskItemRepository = taskItemRepository;
        _taskAssignmentRepository = taskAssignmentRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _taskRecipients = taskRecipients;
        _logger = logger;
        _projectRecipients = projectRecipients;
    }

    public async Task Handle(TaskCommentAddedEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            var task = await _taskItemRepository.GetByIdAsync(notification.TaskId, cancellationToken);
            var taskTitle = task?.Title ?? "công việc";
            var effectiveProjectId = notification.ProjectId ?? task?.ProjectId;
            var effectiveBoardId = notification.BoardId ?? task?.BoardId;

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

            // 1. Gửi thông báo Mention cho người được tag (chỉ gửi cho thành viên active của dự án)
            if (mentionedEmpIds.Count > 0)
            {
                HashSet<Guid>? activeProjectUsers = null;
                if (_projectRecipients is not null && effectiveProjectId.HasValue && effectiveProjectId.Value != Guid.Empty)
                {
                    activeProjectUsers = new HashSet<Guid>(
                        await _projectRecipients.ResolveActiveMembersAsync(
                            effectiveProjectId.Value,
                            Guid.Empty,
                            cancellationToken));
                }

                foreach (var empId in mentionedEmpIds)
                {
                    var profile = await _employeeProfileRepository.GetByIdAsync(empId, cancellationToken)
                        ?? await _employeeProfileRepository.GetByUserIdAsync(empId, cancellationToken);
                    var resolvedUserId = profile is not null && profile.IsActive && profile.UserId != Guid.Empty
                        ? profile.UserId
                        : empId;

                    if (resolvedUserId == Guid.Empty || resolvedUserId == notification.AuthorUserId)
                        continue;

                    if (activeProjectUsers is not null && !activeProjectUsers.Contains(resolvedUserId))
                        continue;

                    mentionedUserIds.Add(resolvedUserId);
                }

                if (mentionedUserIds.Count > 0)
                {
                    await _notificationService.SendToUsersAsync(
                        title: "Bạn được nhắc đến trong bình luận",
                        content: $"Đã nhắc đến bạn trong công việc '{taskTitle}': \"{preview}\"",
                        type: NotificationType.Mention,
                        priority: NotificationPriority.High,
                        senderUserId: notification.AuthorUserId,
                        recipientUserIds: mentionedUserIds,
                        taskId: notification.TaskId,
                        projectId: effectiveProjectId,
                        boardId: effectiveBoardId,
                        notificationCode: "TASK_MENTIONED",
                        cancellationToken: cancellationToken);
                }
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
                        title: "Bình luận mới trên công việc",
                        content: $"Bình luận mới trên công việc '{taskTitle}': \"{preview}\"",
                        type: NotificationType.Comment,
                        priority: NotificationPriority.Normal,
                        senderUserId: notification.AuthorUserId,
                        recipientUserIds: otherUserIds,
                        taskId: notification.TaskId,
                        projectId: effectiveProjectId,
                        boardId: effectiveBoardId,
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
