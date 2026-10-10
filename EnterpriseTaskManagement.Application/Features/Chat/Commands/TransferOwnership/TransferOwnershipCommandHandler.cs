using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class TransferOwnershipCommandHandler
    : ChatHandlerBase,
      IRequestHandler<TransferOwnershipCommand, Result>
{
    public TransferOwnershipCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result> Handle(
        TransferOwnershipCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            true,
            cancellationToken);

        if (conversation is null)
            return Result.Failure(ChatErrors.ConversationNotFound);

        var transferred = conversation.TransferOwnership(
            UserId,
            request.NewOwnerUserId);

        if (transferred.IsFailure)
            return transferred;

        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
