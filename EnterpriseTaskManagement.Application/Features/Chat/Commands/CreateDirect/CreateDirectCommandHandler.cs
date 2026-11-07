using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class CreateDirectCommandHandler
    : ChatHandlerBase,
      IRequestHandler<CreateDirectCommand, Result<ConversationDetail>>
{
    private readonly IChatNotifier _notifier;

    public CreateDirectCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _notifier = notifier;
    }

    public async Task<Result<ConversationDetail>> Handle(
        CreateDirectCommand request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<ConversationDetail>();

        if (UserId == request.TargetUserId)
            return Result.Failure<ConversationDetail>(ChatErrors.CannotChatWithSelf);

        if (!await Chats.IsActiveUserAsync(request.TargetUserId, cancellationToken))
            return Result.Failure<ConversationDetail>(ChatErrors.UsersNotFound);

        var directKey = Conversation.BuildDirectKey(UserId, request.TargetUserId);
        var existing = await Chats.GetDirectAsync(directKey, true, cancellationToken);

        if (existing is not null)
        {
            var mine = existing.Members.FirstOrDefault(m => m.UserId == UserId);
            if (mine is { IsHidden: true })
            {
                mine.Unhide();
                await UnitOfWork.SaveChangesAsync(cancellationToken);
            }

            return Result.Success(await ToDetailAsync(existing, UserId, cancellationToken));
        }

        var created = Conversation.CreateDirect(UserId, request.TargetUserId);
        if (created.IsFailure)
            return Result.Failure<ConversationDetail>(created.Error);

        await Chats.AddConversationAsync(created.Value, cancellationToken);

        try
        {
            await UnitOfWork.SaveChangesAsync(cancellationToken);

            var detail = await ToDetailAsync(
                created.Value,
                UserId,
                cancellationToken);
            var targetDetail = await ToDetailAsync(
                created.Value,
                request.TargetUserId,
                cancellationToken);
            await _notifier.ConversationUpdatedAsync(
                request.TargetUserId,
                targetDetail,
                cancellationToken);

            return Result.Success(detail);
        }
        catch (DbUpdateException)
        {
            var raced = await Chats.GetDirectAsync(
                directKey,
                false,
                cancellationToken);

            return raced is null
                ? Result.Failure<ConversationDetail>(ChatErrors.ConversationNotFound)
                : Result.Success(await ToDetailAsync(raced, UserId, cancellationToken));
        }
    }
}
