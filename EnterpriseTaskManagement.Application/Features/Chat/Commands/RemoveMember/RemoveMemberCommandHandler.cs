using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class RemoveMemberCommandHandler
    : ChatHandlerBase,
      IRequestHandler<RemoveMemberCommand, Result>
{
    public RemoveMemberCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result> Handle(
        RemoveMemberCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            true,
            cancellationToken);

        if (conversation is null)
            return Result.Failure(ChatErrors.ConversationNotFound);

        var removed = conversation.RemoveMember(UserId, request.UserId);
        if (removed.IsFailure)
            return removed;

        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
