using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public abstract class ChatHandlerBase
{
    protected readonly IChatRepository Chats;
    protected readonly ICurrentUser CurrentUser;
    protected readonly IUnitOfWork UnitOfWork;

    protected ChatHandlerBase(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork)
    {
        Chats = chats;
        CurrentUser = currentUser;
        UnitOfWork = unitOfWork;
    }

    protected Guid UserId => CurrentUser.UserId ?? Guid.Empty;

    protected static ConversationDetail Detail(Conversation conversation)
        => new(conversation.Id, conversation.Name, conversation.ConversationType, conversation.ProjectId, conversation.DepartmentId,
            conversation.Description, conversation.AvatarUrl, conversation.LastActivityAt,
            conversation.Members.Select(x => new ConversationMemberDetail(x.UserId, x.Role, x.IsActive, x.JoinedAt, x.IsMuted, x.IsPinned)).ToList());

    protected static MessageListItem MessageItem(Message message)
        => new(message.Id, message.SenderId, message.IsDeleted ? null : message.Content, (int)message.MessageType,
            message.ClientMessageId, message.ReplyToMessageId, message.SentAt, message.EditedAt, message.IsDeleted, null);

    protected static Result<T> InvalidUser<T>() => Result.Failure<T>(ChatErrors.InvalidUser);
}

public sealed class GetConversationsQueryHandler : ChatHandlerBase, IRequestHandler<GetConversationsQuery, Result<IReadOnlyList<ConversationListItem>>>
{
    public GetConversationsQueryHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result<IReadOnlyList<ConversationListItem>>> Handle(GetConversationsQuery request, CancellationToken cancellationToken)
        => UserId == Guid.Empty ? InvalidUser<IReadOnlyList<ConversationListItem>>() : Result.Success<IReadOnlyList<ConversationListItem>>(await Chats.ListConversationsAsync(UserId, request.Search, cancellationToken));
}

public sealed class SearchEmployeesQueryHandler : ChatHandlerBase, IRequestHandler<SearchEmployeesQuery, Result<IReadOnlyList<EmployeeSearchItem>>>
{
    public SearchEmployeesQueryHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result<IReadOnlyList<EmployeeSearchItem>>> Handle(SearchEmployeesQuery request, CancellationToken cancellationToken)
        => UserId == Guid.Empty ? InvalidUser<IReadOnlyList<EmployeeSearchItem>>() : Result.Success<IReadOnlyList<EmployeeSearchItem>>(await Chats.SearchEmployeesAsync(UserId, request.Search, request.DepartmentId, cancellationToken));
}

public sealed class GetConversationQueryHandler : ChatHandlerBase, IRequestHandler<GetConversationQuery, Result<ConversationDetail>>
{
    public GetConversationQueryHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result<ConversationDetail>> Handle(GetConversationQuery request, CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(request.ConversationId, false, cancellationToken);
        return conversation is null ? Result.Failure<ConversationDetail>(ChatErrors.ConversationNotFound) :
            !await Chats.IsActiveMemberAsync(request.ConversationId, UserId, cancellationToken) ? Result.Failure<ConversationDetail>(ChatErrors.NotMember) : Result.Success(Detail(conversation));
    }
}

public sealed class GetMessagesQueryHandler : ChatHandlerBase, IRequestHandler<GetMessagesQuery, Result<IReadOnlyList<MessageListItem>>>
{
    public GetMessagesQueryHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result<IReadOnlyList<MessageListItem>>> Handle(GetMessagesQuery request, CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty) return InvalidUser<IReadOnlyList<MessageListItem>>();
        if (!await Chats.IsActiveMemberAsync(request.ConversationId, UserId, cancellationToken)) return Result.Failure<IReadOnlyList<MessageListItem>>(ChatErrors.NotMember);
        return Result.Success<IReadOnlyList<MessageListItem>>(await Chats.GetMessagesAsync(request.ConversationId, UserId, request.Before, Math.Clamp(request.Limit, 1, 100), cancellationToken));
    }
}

public sealed class CreateDirectCommandHandler : ChatHandlerBase, IRequestHandler<CreateDirectCommand, Result<ConversationDetail>>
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

    public async Task<Result<ConversationDetail>> Handle(CreateDirectCommand request, CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty) return InvalidUser<ConversationDetail>();
        if (UserId == request.TargetUserId) return Result.Failure<ConversationDetail>(ChatErrors.CannotChatWithSelf);
        if (!await Chats.IsActiveUserAsync(request.TargetUserId, cancellationToken)) return Result.Failure<ConversationDetail>(ChatErrors.UsersNotFound);
        var key = Conversation.BuildDirectKey(UserId, request.TargetUserId);
        var existing = await Chats.GetDirectAsync(key, true, cancellationToken);
        if (existing is not null) return Result.Success(Detail(existing));
        var created = Conversation.CreateDirect(UserId, request.TargetUserId);
        if (created.IsFailure) return Result.Failure<ConversationDetail>(created.Error);
        await Chats.AddConversationAsync(created.Value, cancellationToken);
        try
        {
            await UnitOfWork.SaveChangesAsync(cancellationToken);
            var detail = Detail(created.Value);
            await _notifier.ConversationUpdatedAsync(request.TargetUserId, detail, cancellationToken);
            return Result.Success(detail);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            var raced = await Chats.GetDirectAsync(key, false, cancellationToken);
            return raced is null ? Result.Failure<ConversationDetail>(ChatErrors.ConversationNotFound) : Result.Success(Detail(raced));
        }
    }
}

public sealed class CreateGroupCommandHandler : ChatHandlerBase, IRequestHandler<CreateGroupCommand, Result<ConversationDetail>>
{
    private readonly IProjectRepository _projects;
    private readonly IDepartmentRepository _departments;
    public CreateGroupCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork, IProjectRepository projects, IDepartmentRepository departments) : base(chats, currentUser, unitOfWork) { _projects = projects; _departments = departments; }
    public async Task<Result<ConversationDetail>> Handle(CreateGroupCommand request, CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty) return InvalidUser<ConversationDetail>();
        var memberIds = request.Request.MemberUserIds?.Distinct().ToList() ?? [];
        foreach (var userId in memberIds)
            if (!await Chats.IsActiveUserAsync(userId, cancellationToken)) return Result.Failure<ConversationDetail>(ChatErrors.UsersNotFound);
        if (request.Request.Type == ConversationType.Project)
        {
            if (!request.Request.ProjectId.HasValue || !await _projects.ExistsAsync(request.Request.ProjectId.Value, cancellationToken)) return Result.Failure<ConversationDetail>(ChatErrors.InvalidScope);
            if (await _projects.GetMemberAsync(request.Request.ProjectId.Value, UserId, cancellationToken) is null) return Result.Failure<ConversationDetail>(ChatErrors.NotAllowed);
            foreach (var memberId in memberIds)
                if (await _projects.GetMemberAsync(request.Request.ProjectId.Value, memberId, cancellationToken) is null) return Result.Failure<ConversationDetail>(ChatErrors.NotAllowed);
        }
        if (request.Request.Type == ConversationType.Department && (!request.Request.DepartmentId.HasValue || await _departments.GetByIdAsync(request.Request.DepartmentId.Value, cancellationToken) is null)) return Result.Failure<ConversationDetail>(ChatErrors.InvalidScope);
        var created = request.Request.Type switch
        {
            ConversationType.Group => Conversation.CreateGroup(request.Request.Name, UserId, memberIds),
            ConversationType.Project => Conversation.CreateProjectChat(request.Request.Name, UserId, memberIds, request.Request.ProjectId!.Value),
            ConversationType.Department => Conversation.CreateDepartmentChat(request.Request.Name, UserId, memberIds, request.Request.DepartmentId!.Value),
            _ => Result.Failure<Conversation>(ChatErrors.InvalidScope)
        };
        if (created.IsFailure) return Result.Failure<ConversationDetail>(created.Error);
        await Chats.AddConversationAsync(created.Value, cancellationToken);
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(Detail(created.Value));
    }
}

public sealed class SendMessageCommandHandler : ChatHandlerBase, IRequestHandler<SendMessageCommand, Result<MessageListItem>>
{
    private readonly IChatNotifier _notifier;
    public SendMessageCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork, IChatNotifier notifier) : base(chats, currentUser, unitOfWork) { _notifier = notifier; }
    public async Task<Result<MessageListItem>> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty) return InvalidUser<MessageListItem>();
        var conversation = await Chats.GetConversationAsync(request.ConversationId, true, cancellationToken);
        if (conversation is null) return Result.Failure<MessageListItem>(ChatErrors.ConversationNotFound);
        if (conversation.IsArchived) return Result.Failure<MessageListItem>(ChatErrors.ConversationArchived);
        if (!await Chats.IsActiveMemberAsync(request.ConversationId, UserId, cancellationToken)) return Result.Failure<MessageListItem>(ChatErrors.NotMember);
        if (request.ClientMessageId.HasValue)
        {
            var duplicate = await Chats.GetMessageByClientIdAsync(request.ConversationId, UserId, request.ClientMessageId.Value, cancellationToken);
            if (duplicate is not null) return Result.Success(MessageItem(duplicate));
        }
        if (request.ReplyToMessageId.HasValue && !await Chats.ReplyExistsInConversationAsync(request.ConversationId, request.ReplyToMessageId.Value, cancellationToken)) return Result.Failure<MessageListItem>(ChatErrors.ReplyTargetInvalid);
        var created = Message.Create(request.ConversationId, UserId, request.Content, MessageType.Text, request.ReplyToMessageId, request.ClientMessageId);
        if (created.IsFailure) return Result.Failure<MessageListItem>(created.Error);
        conversation.RecordMessage(created.Value.Id, created.Value.SentAt);
        await Chats.AddMessageAsync(created.Value, cancellationToken);
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        var item = MessageItem(created.Value);
        await _notifier.MessageReceivedAsync(request.ConversationId, item, cancellationToken);
        foreach (var memberId in await Chats.GetActiveMemberIdsAsync(request.ConversationId, cancellationToken))
            if (memberId != UserId)
            {
                await _notifier.ConversationUpdatedAsync(memberId, new { conversationId = request.ConversationId, lastMessage = item }, cancellationToken);
                await _notifier.UnreadChangedAsync(memberId, request.ConversationId, 1, cancellationToken);
            }
        return Result.Success(item);
    }
}

public sealed class EditMessageCommandHandler : ChatHandlerBase, IRequestHandler<EditMessageCommand, Result<MessageListItem>>
{
    private readonly IChatNotifier _notifier;
    public EditMessageCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork, IChatNotifier notifier) : base(chats, currentUser, unitOfWork) { _notifier = notifier; }
    public async Task<Result<MessageListItem>> Handle(EditMessageCommand request, CancellationToken cancellationToken)
    {
        var message = await Chats.GetMessageAsync(request.MessageId, true, cancellationToken);
        if (message is null) return Result.Failure<MessageListItem>(ChatErrors.MessageNotFound);
        if (!await Chats.IsActiveMemberAsync(message.ConversationId, UserId, cancellationToken)) return Result.Failure<MessageListItem>(ChatErrors.NotMember);
        var result = message.Edit(UserId, request.Content);
        if (result.IsFailure) return Result.Failure<MessageListItem>(result.Error);
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        var item = MessageItem(message);
        await _notifier.MessageChangedAsync(message.ConversationId, "MessageEdited", item, cancellationToken);
        return Result.Success(item);
    }
}

public sealed class DeleteMessageCommandHandler : ChatHandlerBase, IRequestHandler<DeleteMessageCommand, Result>
{
    private readonly IChatNotifier _notifier;
    public DeleteMessageCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork, IChatNotifier notifier) : base(chats, currentUser, unitOfWork) { _notifier = notifier; }
    public async Task<Result> Handle(DeleteMessageCommand request, CancellationToken cancellationToken)
    {
        var message = await Chats.GetMessageAsync(request.MessageId, true, cancellationToken);
        if (message is null) return Result.Failure(ChatErrors.MessageNotFound);
        var member = await Chats.GetMemberAsync(message.ConversationId, UserId, false, cancellationToken);
        if (member is null || !member.IsActive) return Result.Failure(ChatErrors.NotMember);
        var result = message.Delete(UserId, member.IsManager);
        if (result.IsFailure) return result;
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.MessageChangedAsync(message.ConversationId, "MessageDeleted", MessageItem(message), cancellationToken);
        return Result.Success();
    }
}

public sealed class MarkReadCommandHandler : ChatHandlerBase, IRequestHandler<MarkReadCommand, Result>
{
    private readonly IChatNotifier _notifier;
    public MarkReadCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork, IChatNotifier notifier) : base(chats, currentUser, unitOfWork) { _notifier = notifier; }
    public async Task<Result> Handle(MarkReadCommand request, CancellationToken cancellationToken)
    {
        var message = await Chats.GetMessageAsync(request.LastMessageId, false, cancellationToken);
        if (message is null || message.ConversationId != request.ConversationId) return Result.Failure(ChatErrors.MessageNotFound);
        var member = await Chats.GetMemberAsync(request.ConversationId, UserId, true, cancellationToken);
        if (member is null || !member.IsActive) return Result.Failure(ChatErrors.NotMember);
        var result = member.UpdateLastRead(message.Id, message.SentAt);
        if (result.IsFailure) return result;
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.UnreadChangedAsync(UserId, request.ConversationId, 0, cancellationToken);
        return Result.Success();
    }
}

public sealed class AddMembersCommandHandler : ChatHandlerBase, IRequestHandler<AddMembersCommand, Result<ConversationDetail>>
{
    public AddMembersCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result<ConversationDetail>> Handle(AddMembersCommand request, CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(request.ConversationId, true, cancellationToken);
        if (conversation is null) return Result.Failure<ConversationDetail>(ChatErrors.ConversationNotFound);
        foreach (var userId in request.UserIds.Distinct())
        {
            if (!await Chats.IsActiveUserAsync(userId, cancellationToken)) return Result.Failure<ConversationDetail>(ChatErrors.UsersNotFound);
            var result = conversation.AddMember(UserId, userId);
            if (result.IsFailure) return Result.Failure<ConversationDetail>(result.Error);
        }
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(Detail(conversation));
    }
}

public sealed class RemoveMemberCommandHandler : ChatHandlerBase, IRequestHandler<RemoveMemberCommand, Result>
{
    public RemoveMemberCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result> Handle(RemoveMemberCommand request, CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(request.ConversationId, true, cancellationToken);
        if (conversation is null) return Result.Failure(ChatErrors.ConversationNotFound);
        var result = conversation.RemoveMember(UserId, request.UserId);
        if (result.IsFailure) return result;
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public sealed class ChangeMemberRoleCommandHandler : ChatHandlerBase, IRequestHandler<ChangeMemberRoleCommand, Result>
{
    public ChangeMemberRoleCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result> Handle(ChangeMemberRoleCommand request, CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(request.ConversationId, true, cancellationToken);
        if (conversation is null) return Result.Failure(ChatErrors.ConversationNotFound);
        var result = conversation.ChangeMemberRole(UserId, request.UserId, request.Role);
        if (result.IsFailure) return result;
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public sealed class TransferOwnershipCommandHandler : ChatHandlerBase, IRequestHandler<TransferOwnershipCommand, Result>
{
    public TransferOwnershipCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result> Handle(TransferOwnershipCommand request, CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(request.ConversationId, true, cancellationToken);
        if (conversation is null) return Result.Failure(ChatErrors.ConversationNotFound);
        var result = conversation.TransferOwnership(UserId, request.NewOwnerUserId);
        if (result.IsFailure) return result;
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public sealed class UpdateConversationCommandHandler : ChatHandlerBase, IRequestHandler<UpdateConversationCommand, Result<ConversationDetail>>
{
    public UpdateConversationCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result<ConversationDetail>> Handle(UpdateConversationCommand request, CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(request.ConversationId, true, cancellationToken);
        if (conversation is null) return Result.Failure<ConversationDetail>(ChatErrors.ConversationNotFound);
        if (request.Request.Name is not null) { var renamed = conversation.Rename(UserId, request.Request.Name); if (renamed.IsFailure) return Result.Failure<ConversationDetail>(renamed.Error); }
        if (request.Request.Description is not null || request.Request.AvatarUrl is not null) { var updated = conversation.UpdateInfo(UserId, request.Request.Description, request.Request.AvatarUrl); if (updated.IsFailure) return Result.Failure<ConversationDetail>(updated.Error); }
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(Detail(conversation));
    }
}

public sealed class ArchiveConversationCommandHandler : ChatHandlerBase, IRequestHandler<ArchiveConversationCommand, Result>
{
    public ArchiveConversationCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result> Handle(ArchiveConversationCommand request, CancellationToken cancellationToken)
    {
        var conversation = await Chats.GetConversationAsync(request.ConversationId, true, cancellationToken);
        if (conversation is null) return Result.Failure(ChatErrors.ConversationNotFound);
        var result = request.Archive ? conversation.Archive(UserId) : conversation.Unarchive(UserId);
        if (result.IsFailure) return result;
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public sealed class SetConversationPreferenceCommandHandler : ChatHandlerBase, IRequestHandler<SetConversationPreferenceCommand, Result>
{
    public SetConversationPreferenceCommandHandler(IChatRepository chats, ICurrentUser currentUser, IUnitOfWork unitOfWork) : base(chats, currentUser, unitOfWork) { }
    public async Task<Result> Handle(SetConversationPreferenceCommand request, CancellationToken cancellationToken)
    {
        var member = await Chats.GetMemberAsync(request.ConversationId, UserId, true, cancellationToken);
        if (member is null || !member.IsActive) return Result.Failure(ChatErrors.NotMember);
        if (request.Muted.HasValue) member.SetMuted(request.Muted.Value);
        if (request.Pinned.HasValue) member.SetPinned(request.Pinned.Value);
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
