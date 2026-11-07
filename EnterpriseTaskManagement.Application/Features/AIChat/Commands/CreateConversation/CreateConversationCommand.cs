using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Commands.CreateConversation;

public sealed record CreateConversationCommand(string? Title) : IRequest<Result<ConversationDto>>;

