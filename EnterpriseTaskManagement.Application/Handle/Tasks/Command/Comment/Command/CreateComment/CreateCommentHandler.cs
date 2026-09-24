using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.CreateComment;
public sealed class CreateCommentHandler
    : IRequestHandler<CreateCommentCommand, Result<Guid>>
{
    private readonly ITaskCommentRepository _commentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCommentHandler(
        ITaskCommentRepository commentRepository,
        IUnitOfWork unitOfWork)
    {
        _commentRepository = commentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        CreateCommentCommand request,
        CancellationToken cancellationToken)
    {
        var commentResult = TaskComment.Create(
            request.TaskId,
            request.EmployeeId,
            request.Content);

        if (commentResult.IsFailure)
            return Result.Failure<Guid>(commentResult.Error);

        var comment = commentResult.Value;

        await _commentRepository.AddAsync(
            comment,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success(comment.Id);
    }
}