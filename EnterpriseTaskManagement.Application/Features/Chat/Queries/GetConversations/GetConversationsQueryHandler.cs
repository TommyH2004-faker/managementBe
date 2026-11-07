using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class GetConversationsQueryHandler
    : ChatHandlerBase,
      IRequestHandler<GetConversationsQuery, Result<IReadOnlyList<ConversationListItem>>>
{
    public GetConversationsQueryHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result<IReadOnlyList<ConversationListItem>>> Handle(
        GetConversationsQuery request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<IReadOnlyList<ConversationListItem>>();

        var conversations = await Chats.ListConversationsAsync(
            UserId,
            request.Search,
            request.Scope,
            cancellationToken);

        return Result.Success<IReadOnlyList<ConversationListItem>>(conversations);
    }
}
