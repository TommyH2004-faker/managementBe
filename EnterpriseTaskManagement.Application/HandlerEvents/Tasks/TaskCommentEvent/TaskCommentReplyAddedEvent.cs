using MediatR;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskCommentEvent;

public sealed record TaskCommentReplyAddedEvent(
    Guid TaskId,
    Guid CommentId,
    Guid ParentCommentId,
    Guid AuthorUserId,
    string TaskTitle,
    string Content,
    IReadOnlyList<Guid> MentionedEmployeeIds,
    Guid? ProjectId,
    Guid? BoardId) : INotification;
