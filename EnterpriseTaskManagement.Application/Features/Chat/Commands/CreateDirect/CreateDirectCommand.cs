using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record CreateDirectCommand(Guid TargetUserId)
    : IRequest<Result<ConversationDetail>>;
