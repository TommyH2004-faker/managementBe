using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class DeleteMessageCommandHandler
    : ChatHandlerBase,
      IRequestHandler<DeleteMessageCommand, Result>
{
    private readonly IChatNotifier _notifier;

    public DeleteMessageCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _notifier = notifier;
    }

    public async Task<Result> Handle(
        DeleteMessageCommand request,
        CancellationToken cancellationToken)
    {
        var message = await Chats.GetMessageAsync(request.MessageId, true, cancellationToken);
        if (message is null)
            return Result.Failure(ChatErrors.MessageNotFound);

        var member = await Chats.GetMemberAsync(
            message.ConversationId,
            UserId,
            false,
            cancellationToken);

        if (member is null || !member.IsActive)
            return Result.Failure(ChatErrors.NotMember);

        var deleted = message.Delete(UserId, member.IsManager);
        if (deleted.IsFailure)
            return deleted;

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        await _notifier.MessageChangedAsync(
            message.ConversationId,
            "MessageDeleted",
            ToMessageItem(message),
            cancellationToken);

        return Result.Success();
    }
}
