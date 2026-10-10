using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class GetMessagesQueryHandler
    : ChatHandlerBase,
      IRequestHandler<GetMessagesQuery, Result<IReadOnlyList<MessageListItem>>>
{
    public GetMessagesQueryHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result<IReadOnlyList<MessageListItem>>> Handle(
        GetMessagesQuery request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<IReadOnlyList<MessageListItem>>();

        if (!await Chats.IsActiveMemberAsync(
                request.ConversationId,
                UserId,
                cancellationToken))
        {
            return Result.Failure<IReadOnlyList<MessageListItem>>(ChatErrors.NotMember);
        }

        var messages = await Chats.GetMessagesAsync(
            request.ConversationId,
            UserId,
            request.Before,
            Math.Clamp(request.Limit, 1, 100),
            cancellationToken);

        return Result.Success<IReadOnlyList<MessageListItem>>(messages);
    }
}
