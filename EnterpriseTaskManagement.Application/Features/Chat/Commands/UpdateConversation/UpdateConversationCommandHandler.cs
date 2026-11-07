using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class UpdateConversationCommandHandler
    : ChatHandlerBase,
      IRequestHandler<UpdateConversationCommand, Result<ConversationDetail>>
{
    private readonly IAuditTrail _audit;
    private readonly IChatNotifier _notifier;

    public UpdateConversationCommandHandler(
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

    public async Task<Result<ConversationDetail>> Handle(
        UpdateConversationCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            true,
            cancellationToken);

        if (conversation is null)
            return Result.Failure<ConversationDetail>(ChatErrors.ConversationNotFound);

        MessageListItem? systemItem = null;
        var oldNameBefore = conversation.Name;
        if (request.Request.Name is not null)
        {

            var renamed = conversation.Rename(
                UserId,
                request.Request.Name);

            if (renamed.IsFailure)
                return Result.Failure<ConversationDetail>(renamed.Error);
        }

        if (request.Request.Description is not null ||
            request.Request.AvatarUrl is not null)
        {
            var updated = conversation.UpdateInfo(
                UserId,
                request.Request.Description,
                request.Request.AvatarUrl);

            if (updated.IsFailure)
                return Result.Failure<ConversationDetail>(updated.Error);
        }

        await _audit.RecordAsync(
            AuditModule.System,
            AuditEntityType.Conversation,
            conversation.Id,
            AuditAction.Update,
            $"Cập nhật thông tin cuộc trò chuyện.",
            newValues: new { request.Request.Name, request.Request.Description, request.Request.AvatarUrl },
            cancellationToken: cancellationToken);

        if (request.Request.Name is not null && request.Request.Name.Trim() != oldNameBefore)
        {
            systemItem = await AddSystemMessageAsync(
                conversation,
                $"{await DisplayNameAsync(UserId, cancellationToken)} đã đổi tên nhóm thành {conversation.Name}",
                cancellationToken);
        }

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        var activeUserIds = conversation.Members
            .Where(m => m.IsActive)
            .Select(m => m.UserId)
            .ToList();
        await _notifier.ConversationUpdatedAsync(conversation.Id, activeUserIds, "info_updated", cancellationToken);
        await BroadcastSystemMessageAsync(_notifier, conversation.Id, systemItem, cancellationToken);

        return Result.Success(await ToDetailAsync(conversation, UserId, cancellationToken));
    }
}
