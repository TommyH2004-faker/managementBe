using MediatR;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskCommentEvent;

public sealed record TaskCommentAddedEvent(
    Guid TaskId,
    Guid CommentId,
    Guid AuthorUserId,
    string Content,
    IReadOnlyList<Guid> MentionedEmployeeIds,
    Guid? ParentCommentId = null,
    Guid? ProjectId = null,
    Guid? BoardId = null) : INotification;
