using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record CreateGroupRequest(
    string Name,
    ConversationType Type,
    Guid? ProjectId,
    Guid? DepartmentId,
    IReadOnlyList<Guid> MemberUserIds);
