
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ConversationChat.Command.HideConversation;
public sealed record HideConversationCommand(Guid ConversationId)
    : IRequest<Result>;