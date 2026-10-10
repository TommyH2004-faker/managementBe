using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record ConversationDetail(
    Guid Id,
    string Name,
    ConversationType ConversationType,
    Guid? ProjectId,
    Guid? DepartmentId,
    string? Description,
    string? AvatarUrl,
    DateTime LastActivityAt,
    IReadOnlyList<ConversationMemberDetail> Members);
