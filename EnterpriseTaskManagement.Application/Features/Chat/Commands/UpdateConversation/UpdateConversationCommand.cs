using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record UpdateConversationCommand(
    Guid ConversationId,
    UpdateConversationRequest Request)
    : IRequest<Result<ConversationDetail>>;
