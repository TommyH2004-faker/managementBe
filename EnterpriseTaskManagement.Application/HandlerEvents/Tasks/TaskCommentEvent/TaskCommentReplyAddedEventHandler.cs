using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskCommentEvent;

public sealed class TaskCommentReplyAddedEventHandler
    : INotificationHandler<TaskCommentReplyAddedEvent>
{
    private readonly ITaskCommentRepository _commentRepository;
    private readonly INotificationService _notificationService;
    private readonly ILogger<TaskCommentReplyAddedEventHandler> _logger;

    public TaskCommentReplyAddedEventHandler(
        ITaskCommentRepository commentRepository,
        INotificationService notificationService,
        ILogger<TaskCommentReplyAddedEventHandler> logger)
    {
        _commentRepository = commentRepository;
        _notificationService = notificationService;
        _logger = logger;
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

            var recipients = new[] { parentComment.EmployeeId }
                .Where(userId => userId != notification.AuthorUserId)
                .Distinct()
                .ToArray();

            if (recipients.Length == 0)
                return;

            var preview = notification.Content.Trim();
            if (preview.Length > 100)
                preview = preview[..100] + "…";

            await _notificationService.SendToUsersAsync(
                title: "Có người trả lời trong chuỗi bình luận",
                content: $"Có phản hồi mới trong chuỗi bình luận của task '{notification.TaskTitle}': \"{preview}\"",
                type: NotificationType.Comment,
                priority: NotificationPriority.Normal,
                senderUserId: notification.AuthorUserId,
                recipientUserIds: recipients,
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
