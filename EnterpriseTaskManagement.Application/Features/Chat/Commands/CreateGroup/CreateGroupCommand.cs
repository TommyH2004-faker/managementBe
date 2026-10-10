using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record CreateGroupCommand(CreateGroupRequest Request)
    : IRequest<Result<ConversationDetail>>;
