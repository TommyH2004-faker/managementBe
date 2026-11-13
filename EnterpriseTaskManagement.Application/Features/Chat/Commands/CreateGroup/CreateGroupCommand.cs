using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

[AuthorizePermission(PermissionConstants.Chat.CreateGroup)]
public sealed record CreateGroupCommand(CreateGroupRequest Request)
    : IRequest<Result<ConversationDetail>>;
