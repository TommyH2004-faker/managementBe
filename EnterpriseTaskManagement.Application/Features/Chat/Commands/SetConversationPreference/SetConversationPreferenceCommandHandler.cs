using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class SetConversationPreferenceCommandHandler
    : ChatHandlerBase,
      IRequestHandler<SetConversationPreferenceCommand, Result>
{
    public SetConversationPreferenceCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result> Handle(
        SetConversationPreferenceCommand request,
        CancellationToken cancellationToken)
    {
        var member = await Chats.GetMemberAsync(
            request.ConversationId,
            UserId,
            true,
            cancellationToken);

        if (member is null || !member.IsActive)
            return Result.Failure(ChatErrors.NotMember);

        if (request.Muted.HasValue)
            member.SetMuted(request.Muted.Value);

        if (request.Pinned.HasValue)
            member.SetPinned(request.Pinned.Value);

        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
