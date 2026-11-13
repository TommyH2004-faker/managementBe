using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

[AuthorizePermission(PermissionConstants.Chat.ManageConversations)]
public sealed record ArchiveConversationCommand(Guid ConversationId, bool Archive)
    : IRequest<Result>;
