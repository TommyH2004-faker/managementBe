using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ConversationChat.Command.RemoveReacttion;

public sealed class RemoveReactionCommandHandler
    : ChatHandlerBase,
      IRequestHandler<RemoveReactionCommand, Result>
{
    private readonly IChatRealtimeNotifier _realtime;

    public RemoveReactionCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatRealtimeNotifier realtime)
        : base(chats, currentUser, unitOfWork)
    {
        _realtime = realtime;
    }

    public async Task<Result> Handle(
        RemoveReactionCommand request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<Result>();

        var message = await Chats.GetMessageAsync(
            request.MessageId,
            tracking: false,
            cancellationToken);

        if (message is null)
            return Result.Failure(ChatErrors.MessageNotFound);

        if (message.IsDeleted)
            return Result.Failure(ChatErrors.MessageDeleted);

        var isMember = await Chats.IsActiveMemberAsync(
            message.ConversationId,
            UserId,
            cancellationToken);

        if (!isMember)
            return Result.Failure(ChatErrors.NotConversationMember);

        var reaction = await Chats.GetReactionAsync(
            message.Id,
            UserId,
            tracking: true,
            cancellationToken);

        // Không có reaction thì coi như đã xóa thành công, không cần phát event.
        if (reaction is null)
            return Result.Success();

        await Chats.RemoveReactionAsync(reaction, cancellationToken);
        await UnitOfWork.SaveChangesAsync(cancellationToken);

        var recipientUserIds = await Chats.GetActiveMemberIdsAsync(
            message.ConversationId,
            cancellationToken);

        // Phát realtime: reactionType = null nghĩa là đã gỡ
        await _realtime.ReactionChangedAsync(
            message.ConversationId,
            message.Id,
            UserId,
            reactionType: null,
            reactedAt: DateTime.UtcNow,
            recipientUserIds,
            cancellationToken);

        return Result.Success();
    }
}