
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ConversationChat.Command.HideConversation;
public sealed class HideConversationCommandHandler
    : ChatHandlerBase,
      IRequestHandler<HideConversationCommand, Result>
{
    public HideConversationCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result> Handle(
        HideConversationCommand request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<Result>();

        var member = await Chats.GetMemberAsync(
            request.ConversationId,
            UserId,
            true,
            cancellationToken);

        if (member is null || !member.IsActive)
            return Result.Failure(ChatErrors.NotMember);

        if (member.IsHidden)
            return Result.Success();

        member.Hide();

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}