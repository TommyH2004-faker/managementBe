using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record ChangeMemberRoleCommand(
    Guid ConversationId,
    Guid UserId,
    ConversationMemberRole Role)
    : IRequest<Result>;
