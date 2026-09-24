using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.CreateComment;
public sealed record CreateCommentCommand(
    Guid TaskId,
    Guid EmployeeId,
    string Content
) : IRequest<Result<Guid>>;