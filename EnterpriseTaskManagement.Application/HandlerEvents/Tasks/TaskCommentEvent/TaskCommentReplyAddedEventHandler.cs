using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskCommentEvent;

public sealed class TaskCommentReplyAddedEventHandler
    : INotificationHandler<TaskCommentReplyAddedEvent>
{
    private readonly ITaskCommentRepository _commentRepository;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly INotificationService _notificationService;
    private readonly ILogger<TaskCommentReplyAddedEventHandler> _logger;
    private readonly IProjectNotificationRecipientResolver? _projectRecipients;

    public TaskCommentReplyAddedEventHandler(
        ITaskCommentRepository commentRepository,
        IEmployeeProfileRepository employeeProfileRepository,
        INotificationService notificationService,
        ILogger<TaskCommentReplyAddedEventHandler> logger,
        IProjectNotificationRecipientResolver? projectRecipients = null)
    {
        _commentRepository = commentRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _notificationService = notificationService;
        _logger = logger;
        _projectRecipients = projectRecipients;
    }

    public async Task Handle(
        TaskCommentReplyAddedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var parentComment = await _commentRepository.GetByIdAsync(
                notification.ParentCommentId,
                cancellationToken);

            if (parentComment is null || parentComment.EmployeeId == Guid.Empty)
                return;

            var parentAuthorProfile = await _employeeProfileRepository.GetByIdAsync(parentComment.EmployeeId, cancellationToken)
                ?? await _employeeProfileRepository.GetByUserIdAsync(parentComment.EmployeeId, cancellationToken);

            var parentAuthorUserId = parentAuthorProfile?.UserId is Guid resolvedUserId && resolvedUserId != Guid.Empty
                ? resolvedUserId
                : parentComment.EmployeeId;

            if (parentAuthorUserId == notification.AuthorUserId)
                return;

            // Kiểm tra tác giả comment gốc vẫn còn là thành viên active của dự án
            if (_projectRecipients is not null &&
                notification.ProjectId is Guid replyProjectId &&
                replyProjectId != Guid.Empty)
            {
                var activeProjectUsers = await _projectRecipients.ResolveActiveMembersAsync(
                    replyProjectId,
                    Guid.Empty,
                    cancellationToken);
                if (!activeProjectUsers.Contains(parentAuthorUserId))
                    return;
            }

            // Nếu tác giả comment gốc đã được @mention trong câu trả lời này,
            // họ đã nhận thông báo TASK_MENTIONED nên không gửi trùng TASK_COMMENT_REPLIED.
            if (notification.MentionedEmployeeIds is { Count: > 0 })
            {
                foreach (var mentionedId in notification.MentionedEmployeeIds.Where(id => id != Guid.Empty).Distinct())
                {
                    if (mentionedId == parentAuthorUserId || mentionedId == parentComment.EmployeeId)
                        return;

                    var mentionedProfile = await _employeeProfileRepository.GetByIdAsync(mentionedId, cancellationToken)
                        ?? await _employeeProfileRepository.GetByUserIdAsync(mentionedId, cancellationToken);
                    if (mentionedProfile?.UserId == parentAuthorUserId)
                        return;
                }
            }

            var preview = notification.Content.Trim();
            if (preview.Length > 100)
                preview = preview[..100] + "…";

            await _notificationService.SendToUsersAsync(
                title: "Có người trả lời trong chuỗi bình luận",
                content: $"Có phản hồi mới trong chuỗi bình luận của công việc '{notification.TaskTitle}': \"{preview}\"",
                type: NotificationType.Comment,
                priority: NotificationPriority.Normal,
                senderUserId: notification.AuthorUserId,
                recipientUserIds: new[] { parentAuthorUserId },
                taskId: notification.TaskId,
                projectId: notification.ProjectId,
                boardId: notification.BoardId,
                notificationCode: "TASK_COMMENT_REPLIED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send reply notification for comment {CommentId}",
                notification.CommentId);
        }
    }
}
