using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Queries.GetConversations;

public sealed record GetConversationsQuery : IRequest<Result<List<ConversationDto>>>;

