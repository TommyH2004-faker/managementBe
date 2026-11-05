using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Queries.GetComment;
public sealed class GetTaskCommentsHandler
    : IRequestHandler<
        GetTaskCommentsQuery,
        Result<IReadOnlyList<TaskCommentResponse>>>
{
    private readonly ITaskCommentRepository _repository;

    public GetTaskCommentsHandler(
        ITaskCommentRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<TaskCommentResponse>>> Handle(
        GetTaskCommentsQuery request,
        CancellationToken cancellationToken)
    {
        var comments = await _repository.GetByTaskIdAsync(
            request.TaskId,
            cancellationToken);

        var response = comments
            .Select(x => new TaskCommentResponse(
                x.Id,
                x.TaskId,
                x.ParentCommentId,
                x.EmployeeId,
                x.User.FirstName + " " + x.User.LastName,
                x.Content,
                x.CreatedAt,
                x.UpdatedAt,
                x.IsEdited))
            .ToList();

        return Result.Success<IReadOnlyList<TaskCommentResponse>>(
            response);
    }
}