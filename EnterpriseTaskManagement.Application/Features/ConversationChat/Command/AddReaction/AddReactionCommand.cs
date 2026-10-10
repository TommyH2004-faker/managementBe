using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ConversationChat.Command.AddReaction;
public sealed record AddReactionCommand(
    Guid MessageId,
    MessageReactionType ReactionType
) : IRequest<Result>;