using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record GetConversationQuery(Guid ConversationId)
    : IRequest<Result<ConversationDetail>>;
