using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class TransferOwnershipCommandHandler
    : ChatHandlerBase,
      IRequestHandler<TransferOwnershipCommand, Result>
{
    private readonly IAuditTrail _audit;
    private readonly IChatNotifier _notifier;

    public TransferOwnershipCommandHandler(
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
        TransferOwnershipCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            true,
            cancellationToken);

        if (conversation is null)
            return Result.Failure(ChatErrors.ConversationNotFound);

        var transferred = conversation.TransferOwnership(
            UserId,
            request.NewOwnerUserId);

        if (transferred.IsFailure)
            return transferred;
        await _audit.RecordAsync(
    AuditModule.System, AuditEntityType.Conversation, conversation.Id, AuditAction.Update,
    $"Chuyển quyền chủ nhóm cho user {request.NewOwnerUserId}.",
    newValues: new { request.NewOwnerUserId },
    affectedUserId: request.NewOwnerUserId,
    cancellationToken: cancellationToken);
        var systemItem = await AddSystemMessageAsync(
            conversation,
            $"{await DisplayNameAsync(UserId, cancellationToken)} đã chuyển quyền Người tạo cho {await DisplayNameAsync(request.NewOwnerUserId, cancellationToken)}",
            cancellationToken);

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        var activeUserIds = conversation.Members
            .Where(m => m.IsActive)
            .Select(m => m.UserId)
            .ToList();
        await _notifier.ConversationUpdatedAsync(conversation.Id, activeUserIds, "owner_transferred", cancellationToken);
        await BroadcastSystemMessageAsync(_notifier, conversation.Id, systemItem, cancellationToken);

        return Result.Success();
    }
}
