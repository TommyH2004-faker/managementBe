using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Chat.Commands.UploadAttachment;
public sealed record UploadAttachmentCommand(
    Guid ConversationId, Stream Content, string FileName, long Length)
    : IRequest<Result<AttachmentItem>>;
    public sealed record AttachmentItem(
    Guid Id, string OriginalFileName, string ContentType, long FileSize, int? Width, int? Height);