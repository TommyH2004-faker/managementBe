using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record RemoveMemberCommand(Guid ConversationId, Guid UserId)
    : IRequest<Result>;
