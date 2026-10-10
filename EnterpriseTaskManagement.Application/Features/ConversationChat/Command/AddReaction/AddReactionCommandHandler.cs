using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ConversationChat.Command.AddReaction;

public sealed class AddReactionCommandHandler
    : ChatHandlerBase,
      IRequestHandler<AddReactionCommand, Result>
{
    private readonly IChatRealtimeNotifier _realtime;

    public AddReactionCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatRealtimeNotifier realtime)
        : base(chats, currentUser, unitOfWork)
    {
        _realtime = realtime;
    }

    public async Task<Result> Handle(
        AddReactionCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Kiểm tra CurrentUser
        if (UserId == Guid.Empty)
            return InvalidUser<Result>();

        // 2. Kiểm tra Message tồn tại
        var message = await Chats.GetMessageAsync(
            request.MessageId,
            tracking: true,
            cancellationToken);

        if (message is null)
            return Result.Failure(ChatErrors.MessageNotFound);

        // 3. Không cho reaction message đã bị xóa
        if (message.IsDeleted)
            return Result.Failure(ChatErrors.MessageDeleted);

        // 4. Kiểm tra User hiện tại có trong conversation
        var isMember = await Chats.IsActiveMemberAsync(
            message.ConversationId,
            UserId,
            cancellationToken);

        if (!isMember)
            return Result.Failure(ChatErrors.NotConversationMember);

        // 5. Tìm reaction hiện tại của User
        var existingReaction = await Chats.GetReactionAsync(
            message.Id,
            UserId,
            tracking: true,
            cancellationToken);

        DateTime reactedAt;

        if (existingReaction is null)
        {
            // 6. Chưa có reaction -> tạo mới
            var createResult = MessageReaction.Create(
                message.Id,
                UserId,
                request.ReactionType);

            if (createResult.IsFailure)
                return Result.Failure(createResult.Error);

            await Chats.AddReactionAsync(createResult.Value, cancellationToken);

            await UnitOfWork.SaveChangesAsync(cancellationToken);
            reactedAt = createResult.Value.ReactedAt;
        }
        else if (existingReaction.ReactionType == request.ReactionType)
        {
            // 7. Đã có cùng reaction -> giữ nguyên, không cần phát event
            return Result.Success();
        }
        else
        {
            // 8. Đã có reaction khác -> đổi reaction
            var changeResult = existingReaction.ChangeReaction(request.ReactionType);

            if (changeResult.IsFailure)
                return changeResult;

            await UnitOfWork.SaveChangesAsync(cancellationToken);

            reactedAt = existingReaction.ReactedAt;
        }
        var recipientUserIds = await Chats.GetActiveMemberIdsAsync(
            message.ConversationId,
            cancellationToken);

        // 9. Phát realtime tới mọi connection của các thành viên đang hoạt động
        await _realtime.ReactionChangedAsync(
            message.ConversationId,
            message.Id,
            UserId,
            (int)request.ReactionType,
            reactedAt,
            recipientUserIds,
            cancellationToken);

        return Result.Success();
    }
}