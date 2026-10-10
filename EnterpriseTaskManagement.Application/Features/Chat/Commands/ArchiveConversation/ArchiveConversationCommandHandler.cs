using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class ArchiveConversationCommandHandler
    : ChatHandlerBase,
      IRequestHandler<ArchiveConversationCommand, Result>
{
    public ArchiveConversationCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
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

        var result = request.Archive
            ? conversation.Archive(UserId)
            : conversation.Unarchive(UserId);

        if (result.IsFailure)
            return result;

        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
