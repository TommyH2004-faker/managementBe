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
    public ChangeMemberRoleCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
        _audit = audit;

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
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
