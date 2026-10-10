using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ConversationChat.Queries.GetMessageQuery;

public sealed class GetMessageReactionsQueryHandler
    : ChatHandlerBase,
      IRequestHandler<
          GetMessageReactionsQuery,
          Result<IReadOnlyList<MessageReactionItem>>>
{
    public GetMessageReactionsQueryHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result<IReadOnlyList<MessageReactionItem>>> Handle(
        GetMessageReactionsQuery request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<IReadOnlyList<MessageReactionItem>>();

        var message = await Chats.GetMessageAsync(
            request.MessageId,
            tracking: false,
            cancellationToken);

        if (message is null)
            return Result.Failure<IReadOnlyList<MessageReactionItem>>(
                ChatErrors.MessageNotFound);

        if (message.IsDeleted)
            return Result.Failure<IReadOnlyList<MessageReactionItem>>(
                ChatErrors.MessageDeleted);

        var isMember = await Chats.IsActiveMemberAsync(
            message.ConversationId,
            UserId,
            cancellationToken);

        if (!isMember)
        {
            return Result.Failure<IReadOnlyList<MessageReactionItem>>(
                ChatErrors.NotConversationMember);
        }

        var reactions = await Chats.GetMessageReactionsAsync(
            message.Id,
            cancellationToken);

        var result = reactions
            .Select(reaction => new MessageReactionItem(
                reaction.UserId,
                (int)reaction.ReactionType,
                reaction.ReactedAt))
            .ToList();

        return Result.Success<IReadOnlyList<MessageReactionItem>>(result);
    }
}