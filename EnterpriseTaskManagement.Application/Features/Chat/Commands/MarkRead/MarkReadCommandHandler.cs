using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class MarkReadCommandHandler
    : ChatHandlerBase,
      IRequestHandler<MarkReadCommand, Result>
{
    private readonly IChatNotifier _notifier;

    public MarkReadCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _notifier = notifier;
    }

    public async Task<Result> Handle(
        MarkReadCommand request,
        CancellationToken cancellationToken)
    {
        var message = await Chats.GetMessageAsync(request.LastMessageId, false, cancellationToken);
        if (message is null || message.ConversationId != request.ConversationId)
            return Result.Failure(ChatErrors.MessageNotFound);

        var member = await Chats.GetMemberAsync(
            request.ConversationId,
            UserId,
            true,
            cancellationToken);

        if (member is null || !member.IsActive)
            return Result.Failure(ChatErrors.NotMember);

        var updated = member.UpdateLastRead(message.Id, message.SentAt);
        if (updated.IsFailure)
            return updated;

        await UnitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.UnreadChangedAsync(
            UserId,
            request.ConversationId,
            0,
            cancellationToken);

        return Result.Success();
    }
}
