using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.CreateComment;
// public sealed record CreateCommentCommand(
//     Guid TaskId,
//     Guid EmployeeId,
//     string Content,
//     IReadOnlyList<Guid>? MentionedEmployeeIds = null
// ) : IRequest<Result<Guid>>;
public sealed record CreateCommentCommand(
    Guid TaskId,
    Guid EmployeeId,
    string Content,
    Guid? ParentCommentId,
    List<Guid>? MentionedEmployeeIds)
    : IRequest<Result<Guid>>;