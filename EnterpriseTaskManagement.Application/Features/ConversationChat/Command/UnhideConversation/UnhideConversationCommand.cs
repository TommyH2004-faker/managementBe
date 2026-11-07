using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ConversationChat.Command.UnhideConversation;

public sealed record UnhideConversationCommand(Guid ConversationId)
    : IRequest<Result>;