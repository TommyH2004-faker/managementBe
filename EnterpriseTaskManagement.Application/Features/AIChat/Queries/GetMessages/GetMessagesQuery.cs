using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Queries.GetMessages;

public sealed record GetMessagesQuery(Guid ConversationId) : IRequest<Result<List<ChatMessageDto>>>;

