using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Queries.GetComment;
public sealed record GetTaskCommentsQuery(
    Guid TaskId
) : IRequest<Result<IReadOnlyList<TaskCommentResponse>>>;