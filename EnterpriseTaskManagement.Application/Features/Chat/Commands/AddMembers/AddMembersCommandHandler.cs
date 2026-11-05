using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class AddMembersCommandHandler
    : ChatHandlerBase,
      IRequestHandler<AddMembersCommand, Result<ConversationDetail>>
{
    private readonly IAuditTrail _audit;
    public AddMembersCommandHandler(
        IChatRepository chats,
        IAuditTrail audit,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
        _audit = audit;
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
        await _audit.RecordAsync(
        AuditModule.System, AuditEntityType.Conversation, conversation.Id, AuditAction.AddMember,
        $"Thêm {request.UserIds.Distinct().Count()} thành viên vào cuộc trò chuyện.",
        newValues: new { UserIds = request.UserIds.Distinct().ToList() },
        cancellationToken: cancellationToken);
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(await ToDetailAsync(conversation, UserId, cancellationToken));
    }
}
