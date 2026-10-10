using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record GetMessagesQuery(
    Guid ConversationId,
    DateTime? Before,
    int Limit)
    : IRequest<Result<IReadOnlyList<MessageListItem>>>;
