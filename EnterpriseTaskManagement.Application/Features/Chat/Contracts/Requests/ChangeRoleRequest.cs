using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record ChangeRoleRequest(ConversationMemberRole Role);
