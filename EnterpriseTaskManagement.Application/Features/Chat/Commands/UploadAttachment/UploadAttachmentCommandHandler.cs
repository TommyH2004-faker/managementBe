using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Features.Chat.Commands.UploadAttachment;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Chat.Commands.UploadAttachment;
public sealed class UploadAttachmentCommandHandler
    : ChatHandlerBase,
      IRequestHandler<UploadAttachmentCommand, Result<AttachmentItem>>
{
    public const long MaxBytes = 20L * 1024 * 1024;

    // MIME do SERVER quyết định theo đuôi file, không tin ContentType client gửi.
    // Cố ý không cho .svg/.html/.exe... (XSS, mã thực thi).
    private static readonly Dictionary<string, string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png",
        [".gif"] = "image/gif", [".webp"] = "image/webp",
        [".pdf"] = "application/pdf", [".txt"] = "text/plain", [".csv"] = "text/csv",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xls"] = "application/vnd.ms-excel",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".ppt"] = "application/vnd.ms-powerpoint",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        [".zip"] = "application/zip"
    };

    private readonly IFileStorageService _storage;

    public UploadAttachmentCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IFileStorageService storage)
        : base(chats, currentUser, unitOfWork)
        => _storage = storage;

    public async Task<Result<AttachmentItem>> Handle(
        UploadAttachmentCommand request, CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<AttachmentItem>();

        var originalName = Path.GetFileName(request.FileName);
        var extension = Path.GetExtension(originalName);

        if (request.Length <= 0 || request.Length > MaxBytes ||
            string.IsNullOrWhiteSpace(originalName) ||
            originalName.Length > MessageAttachment.MaxFileNameLength ||
            !Allowed.TryGetValue(extension, out var contentType))
            return Result.Failure<AttachmentItem>(CommonErrors.Validation);

        // Kiểm tra quyền TRƯỚC khi upload, tránh đẩy file lên Cloudinary vô ích
        if (!await Chats.IsActiveMemberAsync(request.ConversationId, UserId, cancellationToken))
            return Result.Failure<AttachmentItem>(ChatErrors.NotConversationMember);

        var uploaded = await _storage.UploadAsync(
            request.Content, originalName, contentType, cancellationToken);

        // GIẢ ĐỊNH: FileStorageResult có property PublicId
        var publicId = uploaded.FileName;

        var created = MessageAttachment.Create(
            request.ConversationId,
            Path.GetFileName(publicId),   // tên ngẫu nhiên phía Cloudinary
            originalName,
            publicId,                      // StoragePath = publicId, KHÔNG lưu SecureUrl
            contentType,
            request.Length,
            UserId);

        if (created.IsFailure)
        {
            await _storage.DeleteAsync(publicId, CancellationToken.None);
            return Result.Failure<AttachmentItem>(created.Error);
        }

        try
        {
            await Chats.AddAttachmentAsync(created.Value, cancellationToken);
            await UnitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Lưu DB lỗi thì xoá file vừa upload để không để lại file mồ côi
            await _storage.DeleteAsync(publicId, CancellationToken.None);
            throw;
        }

        var a = created.Value;
        return Result.Success(new AttachmentItem(
            a.Id, a.OriginalFileName, a.ContentType, a.FileSize, a.Width, a.Height));
    }
}