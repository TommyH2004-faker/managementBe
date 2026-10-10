using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ConversationChat.Command.RemoveReacttion;

public sealed record RemoveReactionCommand(
    Guid MessageId
) : IRequest<Result>;