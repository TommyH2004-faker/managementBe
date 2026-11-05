using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskCommentEvent;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.CreateComment;
public sealed class CreateCommentHandler
    : IRequestHandler<CreateCommentCommand, Result<Guid>>
{
    private readonly ITaskCommentRepository _commentRepository;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPublisher _publisher;
    private readonly ITaskItemRepository _taskRepository;

    public CreateCommentHandler(
        ITaskCommentRepository commentRepository,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        IPublisher publisher,
        ITaskItemRepository taskRepository)
    {
        _commentRepository = commentRepository;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _publisher = publisher;
        _taskRepository = taskRepository;
    }

    public async Task<Result<Guid>> Handle(
        CreateCommentCommand request,
        CancellationToken cancellationToken)
    {
        var commentResult = TaskComment.Create(
            request.TaskId,
            request.EmployeeId,
            request.Content,
            request.ParentCommentId);

        if (commentResult.IsFailure)
            return Result.Failure<Guid>(commentResult.Error);

        var comment = commentResult.Value;

        if (request.ParentCommentId is Guid parentCommentId)
        {
            var parentComment = await _commentRepository.GetByIdAsync(
                parentCommentId,
                cancellationToken);

            if (parentComment is null)
                return Result.Failure<Guid>(CommonErrors.NotFound);

            if (parentComment.TaskId != request.TaskId)
                return Result.Failure<Guid>(CommonErrors.Validation);
        }

        if (request.MentionedEmployeeIds is not null)
        {
            foreach (var mentionedEmpId in request.MentionedEmployeeIds.Where(id => id != Guid.Empty).Distinct())
            {
                comment.AddMention(mentionedEmpId);
            }
        }

        await _commentRepository.AddAsync(
            comment,
            cancellationToken);

        await _activity.RecordAsync(
            ActivityType.CommentAdded,
            request.TaskId,
            "Đã bình luận",
            request.Content.Length > 100 ? request.Content[..100] + "…" : request.Content,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        var task = await _taskRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        await _publisher.Publish(
            new TaskCommentAddedEvent(
                request.TaskId,
                comment.Id,
                request.EmployeeId,
                comment.Content,
                request.MentionedEmployeeIds is null
                    ? Array.Empty<Guid>()
                    : request.MentionedEmployeeIds,
                request.ParentCommentId,
                task?.ProjectId,
                task?.BoardId),
            cancellationToken);

        if (request.ParentCommentId is Guid replyParentCommentId &&
            task is not null)
        {
            await _publisher.Publish(
                new TaskCommentReplyAddedEvent(
                    request.TaskId,
                    comment.Id,
                    replyParentCommentId,
                    request.EmployeeId,
                    task.Title,
                    comment.Content,
                    request.MentionedEmployeeIds is null
                        ? Array.Empty<Guid>()
                        : request.MentionedEmployeeIds,
                    task.ProjectId,
                    task.BoardId),
                cancellationToken);
        }

        return Result.Success(comment.Id);
    }
}