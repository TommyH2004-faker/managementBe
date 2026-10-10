using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Chat.Queries.DownloadAttachmentQuery;
public sealed class DownloadAttachmentQueryHandler
    : ChatHandlerBase,
      IRequestHandler<DownloadAttachmentQuery, Result<AttachmentFile>>
{
    private readonly IFileStorageService _storage;

    public DownloadAttachmentQueryHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IFileStorageService storage)
        : base(chats, currentUser, unitOfWork)
        => _storage = storage;

    public async Task<Result<AttachmentFile>> Handle(
        DownloadAttachmentQuery request, CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<AttachmentFile>();

        var a = await Chats.GetAttachmentAsync(request.AttachmentId, tracking: false, cancellationToken);

        if (a is null || a.IsDeleted)
            return Result.Failure<AttachmentFile>(ChatErrors.AttachmentNotFound);

        if (!await Chats.IsActiveMemberAsync(a.ConversationId, UserId, cancellationToken))
            return Result.Failure<AttachmentFile>(ChatErrors.NotConversationMember);

        // File chưa gắn vào tin nhắn nào thì chỉ người upload được xem
        if (!a.MessageId.HasValue && a.UploadedBy != UserId)
            return Result.Failure<AttachmentFile>(ChatErrors.AttachmentNotFound);

        var stream = await _storage.OpenReadAsync(a.StoragePath, cancellationToken);

        return stream is null
            ? Result.Failure<AttachmentFile>(ChatErrors.AttachmentNotFound)
            : Result.Success(new AttachmentFile(stream, a.ContentType, a.OriginalFileName));
    }
}