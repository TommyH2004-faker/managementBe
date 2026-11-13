using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

[AuthorizePermission(PermissionConstants.Chat.View)]
public sealed record GetMessagesQuery(
    Guid ConversationId,
    DateTime? Before,
    int Limit)
    : IRequest<Result<IReadOnlyList<MessageListItem>>>;
