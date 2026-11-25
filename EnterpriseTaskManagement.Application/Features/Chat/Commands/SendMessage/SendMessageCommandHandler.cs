using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Chat.Commands.UploadAttachment;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using EnterpriseTaskManagement.Domain.Entities.Notification;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;
using NotificationEntity = EnterpriseTaskManagement.Domain.Entities.Notification.Notification;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class SendMessageCommandHandler
    : ChatHandlerBase,
      IRequestHandler<SendMessageCommand, Result<MessageListItem>>
{
    private const int NotificationPreviewLength = 100;

    private readonly IChatNotifier _notifier;
    private readonly INotificationService _notificationService;
    private readonly ILogger<SendMessageCommandHandler> _logger;

    public SendMessageCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IChatNotifier notifier,
        INotificationService notificationService,
        ILogger<SendMessageCommandHandler> logger)
        : base(chats, currentUser, unitOfWork)
    {
        _notifier = notifier;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<Result<MessageListItem>> Handle(
        SendMessageCommand request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<MessageListItem>();

        var content = request.Content?.Trim() ?? string.Empty;
        var attachmentIds = request.AttachmentIds.Distinct().ToList();

        // Phải có chữ hoặc có tệp
        if (content.Length == 0 && attachmentIds.Count == 0)
            return Result.Failure<MessageListItem>(CommonErrors.Validation);

        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            true,
            cancellationToken);

        if (conversation is null)
            return Result.Failure<MessageListItem>(ChatErrors.ConversationNotFound);

        if (conversation.IsArchived)
            return Result.Failure<MessageListItem>(ChatErrors.ConversationArchived);

        if (!await Chats.IsActiveMemberAsync(request.ConversationId, UserId, cancellationToken))
            return Result.Failure<MessageListItem>(ChatErrors.NotMember);

        // Gửi lại cùng clientMessageId => trả tin cũ, không tạo trùng
        // (return sớm ở đây cũng bảo đảm không tạo thông báo trùng)
        if (request.ClientMessageId.HasValue)
        {
            var duplicate = await Chats.GetMessageByClientIdAsync(
                request.ConversationId,
                UserId,
                request.ClientMessageId.Value,
                cancellationToken);

            if (duplicate is not null)
                return Result.Success(ToMessageItem(duplicate));
        }

        if (request.ReplyToMessageId.HasValue &&
            !await Chats.ReplyExistsInConversationAsync(
                request.ConversationId,
                request.ReplyToMessageId.Value,
                cancellationToken))
        {
            return Result.Failure<MessageListItem>(ChatErrors.ReplyTargetInvalid);
        }

        // Danh sách thành viên: dùng cho cả kiểm tra tag lẫn phát thông báo
        var memberIds = await Chats.GetActiveMemberIdsAsync(
            request.ConversationId,
            cancellationToken);

        // Tag: loại trùng, bỏ chính mình, tối đa 20, phải là thành viên đang hoạt động
        var mentionIds = request.MentionedUserIds
            .Where(id => id != UserId)
            .Distinct()
            .ToList();

        if (mentionIds.Count > MessageMention.MaxMentionsPerMessage ||
            mentionIds.Any(id => !memberIds.Contains(id)))
        {
            return Result.Failure<MessageListItem>(CommonErrors.Validation);
        }

        // Tệp: số lượng tìm được phải bằng số id gửi lên
        var attachments = new List<MessageAttachment>();

        if (attachmentIds.Count > 0)
        {
            attachments = await Chats.GetAttachmentsAsync(
                attachmentIds,
                tracking: true,
                cancellationToken);

            if (attachments.Count != attachmentIds.Count)
                return Result.Failure<MessageListItem>(ChatErrors.AttachmentNotFound);
        }

        var messageType = attachments.Count == 0
            ? MessageType.Text
            : attachments.All(a => a.IsImage) ? MessageType.Image : MessageType.File;

        var created = Message.Create(
            request.ConversationId,
            UserId,
            content,
            messageType,
            request.ReplyToMessageId,
            request.ClientMessageId);

        if (created.IsFailure)
            return Result.Failure<MessageListItem>(created.Error);

        var message = created.Value;

        // Gắn tệp (kiểm tra đúng hội thoại, đúng người upload, chưa dùng)
        foreach (var attachment in attachments)
        {
            var attached = attachment.AttachToMessage(
                message.Id,
                request.ConversationId,
                UserId);

            if (attached.IsFailure)
                return Result.Failure<MessageListItem>(attached.Error);
        }

        // Tạo mention trước khi lưu để mọi thứ nằm trong một lần SaveChanges
        var mentions = new List<MessageMention>();

        foreach (var mentionedId in mentionIds)
        {
            var mention = MessageMention.Create(message.Id, mentionedId);

            if (mention.IsFailure)
                return Result.Failure<MessageListItem>(mention.Error);

            mentions.Add(mention.Value);
        }

        // Dữ liệu bổ sung (chỉ đọc): tên người gửi/người được tag, xem trước tin trả lời.
        // Lấy trước khi lưu vì tên người gửi cần cho tiêu đề thông báo.
        var nameIds = mentionIds.Append(UserId).ToList();
        ReplyPreviewItem? replyPreview = null;

        if (request.ReplyToMessageId.HasValue)
        {
            var original = await Chats.GetMessageAsync(
                request.ReplyToMessageId.Value,
                tracking: false,
                cancellationToken);

            if (original is not null)
            {
                nameIds.Add(original.SenderId);

                replyPreview = new ReplyPreviewItem(
                    original.Id,
                    original.SenderId,
                    original.IsDeleted ? null : original.Content,
                    original.IsDeleted);
            }
        }

        var names = await Chats.GetUserNamesAsync(
            nameIds.Distinct().ToList(),
            cancellationToken);

        if (replyPreview is not null)
        {
            replyPreview = replyPreview with
            {
                SenderName = names.GetValueOrDefault(replyPreview.SenderId)
            };
        }

        conversation.RecordMessage(message.Id, message.SentAt);
        await Chats.AddMessageAsync(message, cancellationToken);

        foreach (var mention in mentions)
            await Chats.AddMentionAsync(mention, cancellationToken);

        // Một lần lưu: tin nhắn + tệp + mention
        // Có tin mới: hội thoại đã lưu trữ tự hiện lại ở danh sách chính
        await Chats.UnhideMembersAsync(request.ConversationId, cancellationToken);

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        var item = ToMessageItem(message) with
        {
            ReplyTo = replyPreview,
            SenderName = names.GetValueOrDefault(UserId),
            Attachments = attachments
                .Select(a => new AttachmentItem(
                    a.Id, a.OriginalFileName, a.ContentType, a.FileSize, a.Width, a.Height))
                .ToList(),
            Mentions = mentionIds
                .Select(id => new MentionItem(id, names.GetValueOrDefault(id)))
                .ToList()
        };

        await _notifier.MessageReceivedAsync(
            request.ConversationId,
            item,
            cancellationToken);

        foreach (var memberId in memberIds)
        {
            if (memberId == UserId)
                continue;

            await _notifier.ConversationUpdatedAsync(
                memberId,
                new { conversationId = request.ConversationId, lastMessage = item },
                cancellationToken);

            await _notifier.UnreadChangedAsync(
                memberId,
                request.ConversationId,
                1,
                cancellationToken);
        }

        // Gửi thông báo @mention trong Chat qua INotificationService chung:
        // tự động áp dụng MentionNotificationEnabled, loại trừ người gửi, chống trùng và đẩy SignalR.
        if (mentionIds.Count > 0)
        {
            try
            {
                var senderName = names.GetValueOrDefault(UserId) ?? "Một đồng nghiệp";
                var body = content.Length == 0
                    ? "[Tệp đính kèm]"
                    : content.Length > NotificationPreviewLength
                        ? content[..NotificationPreviewLength] + "…"
                        : content;

                await _notificationService.SendToUsersAsync(
                    title: $"{senderName} đã nhắc đến bạn",
                    content: body,
                    type: NotificationType.Mention,
                    priority: NotificationPriority.Normal,
                    senderUserId: UserId,
                    recipientUserIds: mentionIds,
                    conversationId: request.ConversationId,
                    messageId: message.Id,
                    notificationCode: "CHAT_MENTIONED",
                    excludeSender: true,
                    cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to send chat mention notification for message {MessageId}",
                    message.Id);
            }
        }

        return Result.Success(item);
    }
}