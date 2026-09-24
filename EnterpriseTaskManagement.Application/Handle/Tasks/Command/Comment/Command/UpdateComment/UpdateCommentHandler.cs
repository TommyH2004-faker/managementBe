using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.UpdateComment;
public sealed class UpdateCommentHandler
    : IRequestHandler<UpdateCommentCommand, Result>
{
    private readonly ITaskCommentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateCommentHandler(
        ITaskCommentRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateCommentCommand request,
        CancellationToken cancellationToken)
    {
        var comment = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (comment is null)
            return Result.Failure(CommonErrors.NotFound);

        var result = comment.Update(request.Content);

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}