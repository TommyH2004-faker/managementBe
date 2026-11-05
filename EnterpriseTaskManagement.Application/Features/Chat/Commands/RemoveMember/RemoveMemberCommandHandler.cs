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
    public RemoveMemberCommandHandler(
        IChatRepository chats,
        IAuditTrail audit,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
        _audit = audit;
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

        var removed = conversation.RemoveMember(UserId, request.UserId);
        if (removed.IsFailure)
            return removed;
            await _audit.RecordAsync(
    AuditModule.System, AuditEntityType.Conversation, conversation.Id, AuditAction.RemoveMember,
    $"Gỡ thành viên {request.UserId} khỏi cuộc trò chuyện.",
    oldValues: new { request.UserId },
    affectedUserId: request.UserId,
    cancellationToken: cancellationToken);
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
