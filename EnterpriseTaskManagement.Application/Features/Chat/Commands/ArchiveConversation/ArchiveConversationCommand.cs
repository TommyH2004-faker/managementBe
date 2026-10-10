using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record ArchiveConversationCommand(Guid ConversationId, bool Archive)
    : IRequest<Result>;
