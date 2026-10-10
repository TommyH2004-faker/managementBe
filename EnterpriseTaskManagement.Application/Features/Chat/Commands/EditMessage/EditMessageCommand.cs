using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record EditMessageCommand(Guid MessageId, string Content)
    : IRequest<Result<MessageListItem>>;
