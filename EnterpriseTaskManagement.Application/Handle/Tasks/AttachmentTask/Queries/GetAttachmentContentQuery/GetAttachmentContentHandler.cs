using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachmentContentQuery;

public sealed class GetAttachmentContentHandler
    : IRequestHandler<GetAttachmentContentQuery, Result<AttachmentContentDto>>
{
    private readonly ITaskAttachmentRepository _repository;
    private readonly IFileStorageService _fileStorage;
    private readonly ILogger<GetAttachmentContentHandler> _logger;

    public GetAttachmentContentHandler(
        ITaskAttachmentRepository repository,
        IFileStorageService fileStorage,
        ILogger<GetAttachmentContentHandler> logger)
    {
        _repository = repository;
        _fileStorage = fileStorage;
        _logger = logger;
    }

    public async Task<Result<AttachmentContentDto>> Handle(
        GetAttachmentContentQuery request,
        CancellationToken cancellationToken)
    {
        var attachment = await _repository.GetByIdAsync(
            request.AttachmentId,
            cancellationToken);

        // 1. Không tồn tại
        if (attachment is null)
            return Result.Failure<AttachmentContentDto>(AttachmentError.NotFound);

        // 2. Tồn tại nhưng không thuộc task trong URL
        if (attachment.TaskId != request.TaskId)
            return Result.Failure<AttachmentContentDto>(AttachmentError.NotBelongToTask);

        // TODO: kiểm tra user hiện tại có quyền xem task này không

        // 3. Không lấy được file từ storage (FileName đang lưu publicId)
        var stream = await _fileStorage.OpenReadAsync(
            attachment.FileName,
            cancellationToken);

        if (stream is null)
        {
            _logger.LogWarning(
                "Cannot open file {PublicId} for attachment {AttachmentId}",
                attachment.FileName,
                attachment.Id);

            return Result.Failure<AttachmentContentDto>(AttachmentError.CannotOpenFile);
        }

        return Result.Success(new AttachmentContentDto(
            stream,
            attachment.OriginalFileName,
            attachment.ContentType));
    }
}