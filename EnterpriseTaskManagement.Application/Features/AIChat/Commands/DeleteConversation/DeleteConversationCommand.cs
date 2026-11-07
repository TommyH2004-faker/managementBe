using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Commands.DeleteConversation;

public sealed record DeleteConversationCommand(Guid ConversationId) : IRequest<Result>;

