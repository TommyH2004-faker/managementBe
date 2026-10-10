using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class ChangeMemberRoleCommandHandler
    : ChatHandlerBase,
      IRequestHandler<ChangeMemberRoleCommand, Result>
{
    public ChangeMemberRoleCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result> Handle(
        ChangeMemberRoleCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            true,
            cancellationToken);

        if (conversation is null)
            return Result.Failure(ChatErrors.ConversationNotFound);

        var changed = conversation.ChangeMemberRole(
            UserId,
            request.UserId,
            request.Role);

        if (changed.IsFailure)
            return changed;

        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
