using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.DeleteComment;
public sealed record DeleteCommentCommand(
    Guid Id
) : IRequest<Result>;