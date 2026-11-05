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
    public TransferOwnershipCommandHandler(
        IChatRepository chats,
        IAuditTrail audit,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
        _audit = audit;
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
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
