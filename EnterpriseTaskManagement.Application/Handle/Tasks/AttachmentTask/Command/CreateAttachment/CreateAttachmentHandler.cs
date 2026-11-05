
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.CreateAttachment;
public sealed class CreateAttachmentHandler
    : IRequestHandler<CreateAttachmentCommand, Result<Guid>>
{
    private readonly ITaskAttachmentRepository _repository;
    private readonly IActivityTrail _activity;
    private readonly IFileStorageService _fileStorage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IPublisher _publisher;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp"
    };

    private const long MaxFileSize = 20 * 1024 * 1024;
    public CreateAttachmentHandler(
        ITaskAttachmentRepository repository,
        IActivityTrail activity,
        IFileStorageService fileStorage,
        IUnitOfWork unitOfWork,
        ITaskItemRepository taskRepository,
        IPublisher publisher)
    {
        _repository = repository;
        _activity = activity;   
        _fileStorage = fileStorage;
        _unitOfWork = unitOfWork;
        _taskRepository = taskRepository;
        _publisher = publisher;
    }
    
    public async Task<Result<Guid>> Handle(
        CreateAttachmentCommand request,
        CancellationToken cancellationToken)
    {
    var extension = Path.GetExtension(request.OriginalFileName);

    if (request.FileSize <= 0
        || request.FileSize > MaxFileSize
        || !AllowedExtensions.Contains(extension))
    {
        return Result.Failure<Guid>(CommonErrors.Validation);
    }
        var uploadResult =
            await _fileStorage.UploadAsync(
                request.FileStream,
                request.OriginalFileName,
                request.ContentType,
                cancellationToken);

        var attachmentResult =
            TaskAttachment.Create(
                request.TaskId,
                uploadResult.FileName,
                request.OriginalFileName,
                uploadResult.FileUrl,
                request.ContentType,
                request.FileSize,
                request.UploadedBy);

        if (attachmentResult.IsFailure)
            return Result.Failure<Guid>(
                attachmentResult.Error);

        var attachment = attachmentResult.Value;

        await _repository.AddAsync(
            attachment,
            cancellationToken);
        await _activity.RecordAsync(
    ActivityType.AttachmentAdded, request.TaskId, $"Đã đính kèm tệp '{request.OriginalFileName}'",
    cancellationToken: cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        var task = await _taskRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is not null)
        {
            await _publisher.Publish(
                new TaskAttachmentChangedEvent(
                    task.Id,
                    task.ProjectId,
                    task.BoardId,
                    task.Title,
                    request.UploadedBy,
                    request.OriginalFileName,
                    false),
                cancellationToken);
        }

        return Result.Success(
            attachment.Id);
    }
}