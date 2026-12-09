using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachmentContentQuery;

public sealed class GetAttachmentContentHandler
    : IRequestHandler<GetAttachmentContentQuery, Result<AttachmentContentDto>>
{
    private readonly ITaskAttachmentRepository _repository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly IFileStorageService _fileStorage;
    private readonly ILogger<GetAttachmentContentHandler> _logger;

    public GetAttachmentContentHandler(
        ITaskAttachmentRepository repository,
        ITaskItemRepository taskRepository,
        IProjectAccessService projectAccessService,
        IFileStorageService fileStorage,
        ILogger<GetAttachmentContentHandler> logger)
    {
        _repository = repository;
        _taskRepository = taskRepository;
        _projectAccessService = projectAccessService;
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

        // 3. Kiểm tra người dùng có quyền xem dự án chứa công việc này không
        var task = await _taskRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure<AttachmentContentDto>(AttachmentError.NotFound);

        var canAccess = await _projectAccessService.CanAccessAsync(
            task.ProjectId,
            ProjectAction.View,
            cancellationToken);

        if (!canAccess)
        {
            return Result.Failure<AttachmentContentDto>(new Error(
                "Project.AccessDenied",
                "Bạn không có quyền xem hoặc tải tệp đính kèm này.",
                ErrorType.Forbidden));
        }

        // 4. Không lấy được file từ storage (FileName đang lưu publicId)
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
