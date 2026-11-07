using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record GetConversationsQuery(string? Search, string? Scope = null)
    : IRequest<Result<IReadOnlyList<ConversationListItem>>>;
