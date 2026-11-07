using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class ChangeMemberRoleCommandHandler
    : ChatHandlerBase,
      IRequestHandler<ChangeMemberRoleCommand, Result>
{
    private readonly IAuditTrail _audit;
    private readonly IChatNotifier _notifier;

    public ChangeMemberRoleCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IUnitOfWork unitOfWork,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _audit = audit;
        _notifier = notifier;
    }

    public async Task<Result> Handle(
        ChangeMemberRoleCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            true,
            cancellationToken);

        if (conversation is null)
            return Result.Failure(ChatErrors.ConversationNotFound);

        var changed = conversation.ChangeMemberRole(
            UserId,
            request.UserId,
            request.Role);

        if (changed.IsFailure)
            return changed;
        await _audit.RecordAsync(
    AuditModule.System, AuditEntityType.Conversation, conversation.Id, AuditAction.Update,
    $"Đổi vai trò thành viên {request.UserId} thành {request.Role}.",
    newValues: new { request.Role },
    affectedUserId: request.UserId,
    cancellationToken: cancellationToken);
        var actorName = await DisplayNameAsync(UserId, cancellationToken);
        var targetName = await DisplayNameAsync(request.UserId, cancellationToken);
        var systemItem = await AddSystemMessageAsync(
            conversation,
            request.Role == EnterpriseTaskManagement.Domain.Enums.CommunicationEnum.ConversationMemberRole.Administrator
                ? $"{actorName} đã đặt {targetName} làm quản trị viên"
                : $"{actorName} đã hạ {targetName} xuống thành viên",
            cancellationToken);

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        var activeUserIds = conversation.Members
            .Where(m => m.IsActive)
            .Select(m => m.UserId)
            .ToList();
        await _notifier.ConversationUpdatedAsync(conversation.Id, activeUserIds, "role_changed", cancellationToken);
        await BroadcastSystemMessageAsync(_notifier, conversation.Id, systemItem, cancellationToken);

        return Result.Success();
    }
}
