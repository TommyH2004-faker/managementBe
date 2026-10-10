using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record MarkReadCommand(Guid ConversationId, Guid LastMessageId)
    : IRequest<Result>;
