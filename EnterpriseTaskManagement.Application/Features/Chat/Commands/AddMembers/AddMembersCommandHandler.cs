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
    private readonly IChatNotifier _notifier;

    public AddMembersCommandHandler(
        IChatRepository chats,
        IAuditTrail audit,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _audit = audit;
        _notifier = notifier;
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

        var existingMemberIds = conversation.Members
            .Select(m => m.Id)
            .ToHashSet();

        var addedNames = new List<string>();
        foreach (var userId in request.UserIds.Distinct())
        {
            if (!await Chats.IsActiveUserAsync(userId, cancellationToken))
                return Result.Failure<ConversationDetail>(ChatErrors.UsersNotFound);

            var added = conversation.AddMember(UserId, userId);
            if (added.IsFailure)
                return Result.Failure<ConversationDetail>(added.Error);

            addedNames.Add(await DisplayNameAsync(userId, cancellationToken));
        }

        foreach (var member in conversation.Members)
        {
            if (!existingMemberIds.Contains(member.Id))
            {
                await Chats.AddMemberAsync(member, cancellationToken);
            }
        }
        await _audit.RecordAsync(
        AuditModule.System, AuditEntityType.Conversation, conversation.Id, AuditAction.AddMember,
        $"Thêm {request.UserIds.Distinct().Count()} thành viên vào cuộc trò chuyện.",
        newValues: new { UserIds = request.UserIds.Distinct().ToList() },
        cancellationToken: cancellationToken);
        var actorName = await DisplayNameAsync(UserId, cancellationToken);
        var systemItem = addedNames.Count > 0
            ? await AddSystemMessageAsync(conversation, $"{actorName} đã thêm {string.Join(", ", addedNames)} vào nhóm", cancellationToken)
            : null;

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        var activeUserIds = conversation.Members
            .Where(m => m.IsActive)
            .Select(m => m.UserId)
            .ToList();
        await _notifier.ConversationUpdatedAsync(conversation.Id, activeUserIds, "member_added", cancellationToken);
        await BroadcastSystemMessageAsync(_notifier, conversation.Id, systemItem, cancellationToken);

        return Result.Success(await ToDetailAsync(conversation, UserId, cancellationToken));
    }
}
