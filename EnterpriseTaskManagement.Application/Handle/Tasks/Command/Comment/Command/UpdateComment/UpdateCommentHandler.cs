using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.UpdateComment;
public sealed class UpdateCommentHandler
    : IRequestHandler<UpdateCommentCommand, Result>
{
    private readonly ITaskCommentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser? _currentUser;

    public UpdateCommentHandler(
        ITaskCommentRepository repository,
        IUnitOfWork unitOfWork,
        ICurrentUser? currentUser = null)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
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

        if (_currentUser is not null && !_currentUser.IsAdmin)
        {
            var isAuthor =
                (_currentUser.UserId.HasValue && comment.EmployeeId == _currentUser.UserId.Value) ||
                (_currentUser.EmployeeId.HasValue && comment.EmployeeId == _currentUser.EmployeeId.Value);

            if (!isAuthor)
            {
                return Result.Failure(new Error(
                    "Comment.EditForbidden",
                    "Chỉ người viết bình luận mới có quyền chỉnh sửa bình luận này.",
                    ErrorType.Forbidden));
            }
        }

        var result = comment.Update(request.Content);

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}