using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class UpdateConversationCommandHandler
    : ChatHandlerBase,
      IRequestHandler<UpdateConversationCommand, Result<ConversationDetail>>
{
    public UpdateConversationCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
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

        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(await ToDetailAsync(conversation, UserId, cancellationToken));
    }
}
