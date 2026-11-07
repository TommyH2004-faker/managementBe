using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Commands.SendMessage;

public sealed record SendMessageCommand(
    Guid ConversationId,
    string Message,
    bool IncludeSources = true) : IRequest<Result<SendMessageResponse>>;

