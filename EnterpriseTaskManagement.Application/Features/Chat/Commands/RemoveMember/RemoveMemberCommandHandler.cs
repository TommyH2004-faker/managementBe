using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class RemoveMemberCommandHandler
    : ChatHandlerBase,
      IRequestHandler<RemoveMemberCommand, Result>
{
    private readonly IAuditTrail _audit;
    private readonly IChatNotifier _notifier;

    public RemoveMemberCommandHandler(
        IChatRepository chats,
        IAuditTrail audit,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _audit = audit;
        _notifier = notifier;
    }

    public async Task<Result> Handle(
        RemoveMemberCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            true,
            cancellationToken);

        if (conversation is null)
            return Result.Failure(ChatErrors.ConversationNotFound);

        var isSelf = (UserId == request.UserId);
        var wasOwner = isSelf && conversation.IsOwner(UserId);

        var removed = conversation.RemoveMember(UserId, request.UserId);
        if (removed.IsFailure)
            return removed;
            await _audit.RecordAsync(
    AuditModule.System, AuditEntityType.Conversation, conversation.Id, AuditAction.RemoveMember,
    $"Gỡ thành viên {request.UserId} khỏi cuộc trò chuyện.",
    oldValues: new { request.UserId },
    affectedUserId: request.UserId,
    cancellationToken: cancellationToken);
        var actorName = await DisplayNameAsync(UserId, cancellationToken);
        string systemText;
        if (isSelf)
        {
            var newOwner = wasOwner
                ? conversation.Members.FirstOrDefault(m =>
                    m.IsActive &&
                    m.Role == EnterpriseTaskManagement.Domain.Enums.CommunicationEnum.ConversationMemberRole.Owner)
                : null;
            systemText = newOwner is not null
                ? $"{actorName} đã rời nhóm · {await DisplayNameAsync(newOwner.UserId, cancellationToken)} trở thành Người tạo"
                : $"{actorName} đã rời nhóm";
        }
        else
        {
            systemText = $"{actorName} đã xóa {await DisplayNameAsync(request.UserId, cancellationToken)} khỏi nhóm";
        }

        var systemItem = await AddSystemMessageAsync(conversation, systemText, cancellationToken);

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        var reason = isSelf ? "self_left" : "removed";
        await _notifier.ConversationMemberRemovedAsync(request.UserId, conversation.Id, reason, cancellationToken);
        await BroadcastSystemMessageAsync(_notifier, conversation.Id, systemItem, cancellationToken);

        var remainingUserIds = conversation.Members
            .Where(m => m.IsActive)
            .Select(m => m.UserId)
            .ToList();
        await _notifier.ConversationUpdatedAsync(conversation.Id, remainingUserIds, "member_removed", cancellationToken);

        return Result.Success();
    }
}
