using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record TransferOwnershipCommand(
    Guid ConversationId,
    Guid NewOwnerUserId)
    : IRequest<Result>;
