using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;
using MediatR;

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

public sealed record ConversationMemberDetail(
    Guid UserId,
    ConversationMemberRole Role,
    bool IsActive,
    DateTime JoinedAt,
    bool IsMuted,
    bool IsPinned);

public sealed record CreateDirectRequest(Guid TargetUserId);
public sealed record CreateGroupRequest(
    string Name,
    ConversationType Type,
    Guid? ProjectId,
    Guid? DepartmentId,
    IReadOnlyList<Guid> MemberUserIds);
public sealed record AddMembersRequest(IReadOnlyList<Guid> UserIds);
public sealed record ChangeRoleRequest(ConversationMemberRole Role);
public sealed record TransferOwnershipRequest(Guid NewOwnerUserId);
public sealed record UpdateConversationRequest(string? Name, string? Description, string? AvatarUrl);
public sealed record SendMessageRequest(string Content, Guid? ClientMessageId, Guid? ReplyToMessageId);
public sealed record EditMessageRequest(string Content);
public sealed record MarkReadRequest(Guid LastMessageId);

public sealed record GetConversationsQuery(string? Search) : IRequest<Result<IReadOnlyList<ConversationListItem>>>;
public sealed record SearchEmployeesQuery(string? Search, Guid? DepartmentId) : IRequest<Result<IReadOnlyList<EmployeeSearchItem>>>;
public sealed record GetConversationQuery(Guid ConversationId) : IRequest<Result<ConversationDetail>>;
public sealed record GetMessagesQuery(Guid ConversationId, DateTime? Before, int Limit) : IRequest<Result<IReadOnlyList<MessageListItem>>>;
public sealed record CreateDirectCommand(Guid TargetUserId) : IRequest<Result<ConversationDetail>>;
public sealed record CreateGroupCommand(CreateGroupRequest Request) : IRequest<Result<ConversationDetail>>;
public sealed record SendMessageCommand(Guid ConversationId, string Content, Guid? ClientMessageId, Guid? ReplyToMessageId) : IRequest<Result<MessageListItem>>;
public sealed record EditMessageCommand(Guid MessageId, string Content) : IRequest<Result<MessageListItem>>;
public sealed record DeleteMessageCommand(Guid MessageId) : IRequest<Result>;
public sealed record MarkReadCommand(Guid ConversationId, Guid LastMessageId) : IRequest<Result>;
public sealed record AddMembersCommand(Guid ConversationId, IReadOnlyList<Guid> UserIds) : IRequest<Result<ConversationDetail>>;
public sealed record RemoveMemberCommand(Guid ConversationId, Guid UserId) : IRequest<Result>;
public sealed record ChangeMemberRoleCommand(Guid ConversationId, Guid UserId, ConversationMemberRole Role) : IRequest<Result>;
public sealed record TransferOwnershipCommand(Guid ConversationId, Guid NewOwnerUserId) : IRequest<Result>;
public sealed record UpdateConversationCommand(Guid ConversationId, UpdateConversationRequest Request) : IRequest<Result<ConversationDetail>>;
public sealed record ArchiveConversationCommand(Guid ConversationId, bool Archive) : IRequest<Result>;
public sealed record SetConversationPreferenceCommand(Guid ConversationId, bool? Muted, bool? Pinned) : IRequest<Result>;
