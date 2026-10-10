using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class EditMessageCommandHandler
    : ChatHandlerBase,
      IRequestHandler<EditMessageCommand, Result<MessageListItem>>
{
    private readonly IChatNotifier _notifier;

    public EditMessageCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _notifier = notifier;
    }

    public async Task<Result<MessageListItem>> Handle(
        EditMessageCommand request,
        CancellationToken cancellationToken)
    {
        var message = await Chats.GetMessageAsync(request.MessageId, true, cancellationToken);
        if (message is null)
            return Result.Failure<MessageListItem>(ChatErrors.MessageNotFound);

        if (!await Chats.IsActiveMemberAsync(message.ConversationId, UserId, cancellationToken))
            return Result.Failure<MessageListItem>(ChatErrors.NotMember);

        var edited = message.Edit(UserId, request.Content);
        if (edited.IsFailure)
            return Result.Failure<MessageListItem>(edited.Error);

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        var item = ToMessageItem(message);
        await _notifier.MessageChangedAsync(
            message.ConversationId,
            "MessageEdited",
            item,
            cancellationToken);

        return Result.Success(item);
    }
}
