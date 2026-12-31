using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Commands.RenameConversation;

public sealed record RenameConversationCommand(Guid ConversationId, string Title)
    : IRequest<Result<ConversationDto>>;
