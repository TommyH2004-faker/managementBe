using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class ArchiveConversationCommandHandler
    : ChatHandlerBase,
      IRequestHandler<ArchiveConversationCommand, Result>
{
    private readonly IAuditTrail _audit;
    private readonly IChatNotifier _notifier;

    public ArchiveConversationCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _audit = audit;
        _notifier = notifier;
    }

    public async Task<Result> Handle(
        ArchiveConversationCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            true,
            cancellationToken);

        if (conversation is null)
            return Result.Failure(ChatErrors.ConversationNotFound);

        var activeUserIds = conversation.Members
            .Where(m => m.IsActive)
            .Select(m => m.UserId)
            .ToList();

        var result = request.Archive
            ? conversation.Archive(UserId)
            : conversation.Unarchive(UserId);

        if (result.IsFailure)
            return result;

        await _audit.RecordAsync(
            AuditModule.System,
            AuditEntityType.Conversation,
            conversation.Id,
            request.Archive ? AuditAction.Delete : AuditAction.Update,
            request.Archive ? "Lưu trữ (giải tán) cuộc trò chuyện." : "Khôi phục cuộc trò chuyện.",
            cancellationToken: cancellationToken);

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        if (request.Archive)
        {
            await _notifier.ConversationDeletedAsync(conversation.Id, activeUserIds, cancellationToken);
        }
        else
        {
            await _notifier.ConversationUpdatedAsync(conversation.Id, activeUserIds, "info_updated", cancellationToken);
        }

        return Result.Success();
    }
}
