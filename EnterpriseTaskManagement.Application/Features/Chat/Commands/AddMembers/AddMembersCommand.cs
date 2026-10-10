using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record AddMembersCommand(
    Guid ConversationId,
    IReadOnlyList<Guid> UserIds)
    : IRequest<Result<ConversationDetail>>;
