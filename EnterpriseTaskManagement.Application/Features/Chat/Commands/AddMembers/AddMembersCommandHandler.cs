using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class AddMembersCommandHandler
    : ChatHandlerBase,
      IRequestHandler<AddMembersCommand, Result<ConversationDetail>>
{
    public AddMembersCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result<ConversationDetail>> Handle(
        AddMembersCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            true,
            cancellationToken);

        if (conversation is null)
            return Result.Failure<ConversationDetail>(ChatErrors.ConversationNotFound);

        foreach (var userId in request.UserIds.Distinct())
        {
            if (!await Chats.IsActiveUserAsync(userId, cancellationToken))
                return Result.Failure<ConversationDetail>(ChatErrors.UsersNotFound);

            var added = conversation.AddMember(UserId, userId);
            if (added.IsFailure)
                return Result.Failure<ConversationDetail>(added.Error);
        }

        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(await ToDetailAsync(conversation, UserId, cancellationToken));
    }
}
