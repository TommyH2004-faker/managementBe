using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record GetConversationsQuery(string? Search)
    : IRequest<Result<IReadOnlyList<ConversationListItem>>>;
