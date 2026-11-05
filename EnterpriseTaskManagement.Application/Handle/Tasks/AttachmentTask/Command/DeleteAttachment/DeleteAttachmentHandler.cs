using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.DeleteAttachment;

public sealed class DeleteAttachmentHandler
    : IRequestHandler<DeleteAttachmentCommand, Result>
{
    private readonly ITaskAttachmentRepository _repository;
    private readonly IActivityTrail _activity;
    private readonly IFileStorageService _fileStorage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DeleteAttachmentHandler> _logger;
    private readonly ITaskItemRepository _taskRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public DeleteAttachmentHandler(
        ITaskAttachmentRepository repository,
        IFileStorageService fileStorage,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ILogger<DeleteAttachmentHandler> logger,
        ITaskItemRepository taskRepository,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _repository = repository;
        _fileStorage = fileStorage;
        _unitOfWork = unitOfWork;
        _activity = activity;
        _logger = logger;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result> Handle(
        DeleteAttachmentCommand request,
        CancellationToken cancellationToken)
    {
        var attachment = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (attachment is null)
            return Result.Failure(CommonErrors.NotFound);

        // TODO: kiểm tra user hiện tại có quyền xóa attachment này không
        // (người upload, hoặc thành viên có quyền trên task)

        // Lấy publicId trước khi entity bị đánh dấu xóa
        var publicId = attachment.FileName;

        var result = attachment.Delete();

        if (result.IsFailure)
            return result;
        await _activity.RecordAsync(
    ActivityType.AttachmentDeleted, attachment.TaskId, $"Đã xoá tệp '{attachment.OriginalFileName}'",
    cancellationToken: cancellationToken);
        // Lưu DB trước. Nếu bước này lỗi thì file trên Cloudinary vẫn còn nguyên,
        // không bị mất file mà DB vẫn tham chiếu tới.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var task = await _taskRepository.GetByIdAsync(attachment.TaskId, cancellationToken);
        if (task is not null && _currentUser.UserId is Guid actorUserId)
        {
            await _publisher.Publish(
                new TaskAttachmentChangedEvent(
                    task.Id,
                    task.ProjectId,
                    task.BoardId,
                    task.Title,
                    actorUserId,
                    attachment.OriginalFileName,
                    true),
                cancellationToken);
        }

        // Xóa file sau, làm theo kiểu best-effort:
        // lỗi ở đây không được làm hỏng thao tác xóa mà user đã thấy thành công.
        try
        {
            await _fileStorage.DeleteAsync(publicId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to delete file {PublicId} from storage for attachment {AttachmentId}",
                publicId,
                request.Id);
        }

        return Result.Success();
    }
}