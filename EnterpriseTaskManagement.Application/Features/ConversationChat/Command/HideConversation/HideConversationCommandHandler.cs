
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
    private readonly IChatNotifier _notifier;

    public HideConversationCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _notifier = notifier;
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

        await _notifier.ConversationUpdatedAsync(
            UserId,
            new { conversationId = request.ConversationId, reason = "hidden" },
            cancellationToken);

        return Result.Success();
    }
}