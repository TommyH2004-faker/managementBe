
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.DeleteComment;

public sealed class DeleteCommentHandler
    : IRequestHandler<DeleteCommentCommand, Result>
{
    private readonly ITaskCommentRepository _repository;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteCommentHandler(
        ITaskCommentRepository repository,
        IActivityTrail activity,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _activity = activity;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        DeleteCommentCommand request,
        CancellationToken cancellationToken)
    {
        var comment = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (comment is null)
            return Result.Failure(CommonErrors.NotFound);

        var result = comment.Delete();

        if (result.IsFailure)
            return result;
        await _activity.RecordAsync(
    ActivityType.CommentDeleted, comment.TaskId, "Đã xoá một bình luận",
    cancellationToken: cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}