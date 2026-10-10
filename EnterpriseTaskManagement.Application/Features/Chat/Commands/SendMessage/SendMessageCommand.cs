using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record SendMessageCommand(
    Guid ConversationId,
    string Content,
    Guid? ClientMessageId,
    Guid? ReplyToMessageId,
    IReadOnlyList<Guid> MentionedUserIds,
    IReadOnlyList<Guid> AttachmentIds)
    : IRequest<Result<MessageListItem>>;
