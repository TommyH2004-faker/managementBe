using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ConversationChat.Command.UnhideConversation;

/// <summary>Bỏ lưu trữ: đưa hội thoại trở lại danh sách chính của riêng người dùng.</summary>
public sealed class UnhideConversationCommandHandler
    : ChatHandlerBase,
      IRequestHandler<UnhideConversationCommand, Result>
{
    private readonly IChatNotifier _notifier;

    public UnhideConversationCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _notifier = notifier;
    }

    public async Task<Result> Handle(
        UnhideConversationCommand request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<Result>();

        var member = await Chats.GetMemberAsync(
            request.ConversationId, UserId, true, cancellationToken);

        if (member is null || !member.IsActive)
            return Result.Failure(ChatErrors.NotMember);

        if (!member.IsHidden)
            return Result.Success();

        member.Unhide();
        await UnitOfWork.SaveChangesAsync(cancellationToken);

        await _notifier.ConversationUpdatedAsync(
            UserId,
            new { conversationId = request.ConversationId, reason = "unhidden" },
            cancellationToken);

        return Result.Success();
    }
}