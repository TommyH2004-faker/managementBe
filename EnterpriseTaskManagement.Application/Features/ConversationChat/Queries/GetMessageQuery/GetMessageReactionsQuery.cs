using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ConversationChat.Queries.GetMessageQuery;

public sealed record GetMessageReactionsQuery(
    Guid MessageId
) : IRequest<Result<IReadOnlyList<MessageReactionItem>>>;
public sealed record MessageReactionItem(
    Guid UserId,
    int ReactionType,
    DateTime ReactedAt
);