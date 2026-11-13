using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Features.ConversationChat.Queries.GetMessageQuery;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

namespace EnterpriseTaskManagement.Application.Common;

public abstract class ChatHandlerBase
{
    protected readonly IChatRepository Chats;
    protected readonly ICurrentUser CurrentUser;
    protected readonly IUnitOfWork UnitOfWork;

    protected ChatHandlerBase(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        Chats = chats;
        CurrentUser = currentUser;
        UnitOfWork = unitOfWork;
    }

    protected Guid UserId => CurrentUser.UserId ?? Guid.Empty;

    protected async Task<ConversationDetail> ToDetailAsync(
        Conversation conversation,
        Guid viewerUserId,
        CancellationToken cancellationToken)
    {
        // Lấy tên cuộc trò chuyện.
        // Với chat trực tiếp, hiển thị tên người còn lại.
        var name = conversation.ConversationType == ConversationType.Direct
            ? await Chats.GetOtherMemberNameAsync(
                conversation.Id,
                viewerUserId,
                cancellationToken) ?? conversation.Name
            : conversation.Name;

        // Lấy danh sách ID thành viên trong cuộc trò chuyện.
        var memberUserIds = conversation.Members
            .Select(member => member.UserId)
            .Distinct()
            .ToArray();

        // Lấy tên và thời điểm hoạt động gần nhất của tất cả thành viên.
        var userNames = await Chats.GetUserNamesAsync(
            memberUserIds,
            cancellationToken);
        var userLastSeen = await Chats.GetUserLastSeenAsync(
            memberUserIds,
            cancellationToken);

        Guid? otherUserId = null;
        DateTime? otherUserLastSeen = null;
        if (conversation.ConversationType == ConversationType.Direct)
        {
            var otherMember = conversation.Members.FirstOrDefault(m => m.UserId != viewerUserId && m.IsActive)
                ?? conversation.Members.FirstOrDefault(m => m.UserId != viewerUserId);
            otherUserId = otherMember?.UserId;
            if (otherUserId.HasValue && userLastSeen.TryGetValue(otherUserId.Value, out var seen))
            {
                otherUserLastSeen = seen;
            }
        }

        return new ConversationDetail(
            conversation.Id,
            name,
            conversation.ConversationType,
            conversation.ProjectId,
            conversation.DepartmentId,
            conversation.Description,
            conversation.AvatarUrl,
            conversation.LastActivityAt,
            conversation.Members
                .Select(member =>
                {
                    var fullName = userNames.TryGetValue(
                        member.UserId,
                        out var resolvedName)
                        && !string.IsNullOrWhiteSpace(resolvedName)
                            ? resolvedName
                            : "Thành viên";

                    userLastSeen.TryGetValue(member.UserId, out var memberSeenAt);

                    return new ConversationMemberDetail(
                        member.UserId,
                        fullName,
                        member.Role,
                        member.IsActive,
                        member.JoinedAt,
                        member.IsMuted,
                        member.IsPinned,
                        memberSeenAt);
                })
                .ToList(),
            otherUserId,
            otherUserLastSeen);
    }

    protected static MessageListItem ToMessageItem(Message message)
        => new(
            message.Id,
            message.SenderId,
            message.IsDeleted ? null : message.Content,
            (int)message.MessageType,
            message.ClientMessageId,
            message.ReplyToMessageId,
            message.SentAt,
            message.EditedAt,
            message.IsDeleted,
            null,
            Array.Empty<MessageReactionItem>())
        {
            ConversationId = message.ConversationId
        };

    /// <summary>Tên hiển thị của một người dùng (dùng cho tin hệ thống).</summary>
    protected async Task<string> DisplayNameAsync(Guid userId, CancellationToken cancellationToken)
    {
        var names = await Chats.GetUserNamesAsync(new[] { userId }, cancellationToken);
        return names.TryGetValue(userId, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : "Thành viên";
    }

    /// <summary>
    /// Tạo tin hệ thống (chưa SaveChanges). Gọi BroadcastSystemMessageAsync sau khi lưu.
    /// </summary>
    protected async Task<MessageListItem?> AddSystemMessageAsync(
        Conversation conversation,
        string content,
        CancellationToken cancellationToken)
    {
        var created = Message.CreateSystem(conversation.Id, UserId, content);
        if (created.IsFailure)
            return null;

        conversation.RecordMessage(created.Value.Id, created.Value.SentAt);
        await Chats.AddMessageAsync(created.Value, cancellationToken);

        return ToMessageItem(created.Value) with
        {
            SenderName = await DisplayNameAsync(UserId, cancellationToken)
        };
    }

    protected static Task BroadcastSystemMessageAsync(
        IChatNotifier notifier,
        Guid conversationId,
        MessageListItem? item,
        CancellationToken cancellationToken)
        => item is null
            ? Task.CompletedTask
            : notifier.MessageReceivedAsync(conversationId, item, cancellationToken);

    protected static Result<T> InvalidUser<T>()
        => Result.Failure<T>(ChatErrors.InvalidUser);
}
