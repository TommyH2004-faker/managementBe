using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record SetConversationPreferenceCommand(
    Guid ConversationId,
    bool? Muted,
    bool? Pinned)
    : IRequest<Result>;
