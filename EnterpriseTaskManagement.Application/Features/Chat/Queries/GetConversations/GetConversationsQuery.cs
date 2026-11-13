using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

[AuthorizePermission(PermissionConstants.Chat.View)]
public sealed record GetConversationsQuery(string? Search, string? Scope = null)
    : IRequest<Result<IReadOnlyList<ConversationListItem>>>;
