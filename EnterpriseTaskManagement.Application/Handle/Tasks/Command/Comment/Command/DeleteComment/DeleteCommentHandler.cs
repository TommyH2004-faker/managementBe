
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.DeleteComment;

public sealed class DeleteCommentHandler
    : IRequestHandler<DeleteCommentCommand, Result>
{
    private readonly ITaskCommentRepository _repository;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public DeleteCommentHandler(
        ITaskCommentRepository repository,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ITaskItemRepository? taskRepository = null,
        ICurrentUser? currentUser = null,
        IProjectAccessService? projectAccessService = null)
    {
        _repository = repository;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _projectAccessService = projectAccessService;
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

        if (_currentUser is not null && !_currentUser.IsAdmin)
        {
            var isAuthor =
                (_currentUser.UserId.HasValue && comment.EmployeeId == _currentUser.UserId.Value) ||
                (_currentUser.EmployeeId.HasValue && comment.EmployeeId == _currentUser.EmployeeId.Value);

            var isManager = false;
            if (!isAuthor && _taskRepository is not null && _projectAccessService is not null && _currentUser.UserId.HasValue)
            {
                var task = await _taskRepository.GetByIdAsync(comment.TaskId, cancellationToken);
                if (task is not null)
                {
                    isManager = await _projectAccessService.IsProjectManagerAsync(task.ProjectId, _currentUser.UserId.Value, cancellationToken);
                }
            }

            if (!isAuthor && !isManager)
            {
                return Result.Failure(new Error(
                    "Comment.DeleteForbidden",
                    "Chỉ người viết bình luận, Quản lý dự án hoặc Quản trị viên mới có quyền xóa bình luận này.",
                    ErrorType.Forbidden));
            }
        }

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