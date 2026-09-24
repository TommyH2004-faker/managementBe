
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.UpdateComment;
public sealed record UpdateCommentCommand(
    Guid Id,
    string Content
) : IRequest<Result>;