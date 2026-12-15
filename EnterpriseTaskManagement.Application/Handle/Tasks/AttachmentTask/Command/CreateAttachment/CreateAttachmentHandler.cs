
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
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
    private readonly IPublisher? _publisher;
    private readonly IProjectRepository? _projectRepository;
    private readonly IProjectAccessService? _projectAccessService;
    private readonly ICurrentUser? _currentUser;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".csv",
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp",
        ".zip", ".rar", ".7z"
    };

    private static readonly HashSet<string> BlockedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".bat", ".cmd", ".sh", ".php", ".js", ".vbs", ".msi", ".dll", ".ps1", ".jar"
    };

    private const long MaxFileSize = 25 * 1024 * 1024; // 25MB
    private const long MaxProjectStorage = 500 * 1024 * 1024; // 500MB

    public CreateAttachmentHandler(
        ITaskAttachmentRepository repository,
        IActivityTrail activity,
        IFileStorageService fileStorage,
        IUnitOfWork unitOfWork,
        ITaskItemRepository taskRepository,
        IPublisher? publisher = null,
        IProjectRepository? projectRepository = null,
        IProjectAccessService? projectAccessService = null,
        ICurrentUser? currentUser = null)
    {
        _repository = repository;
        _activity = activity;   
        _fileStorage = fileStorage;
        _unitOfWork = unitOfWork;
        _taskRepository = taskRepository;
        _publisher = publisher;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _currentUser = currentUser;
    }
    
    public async Task<Result<Guid>> Handle(
        CreateAttachmentCommand request,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(request.OriginalFileName);

        if (BlockedExtensions.Contains(extension) || !AllowedExtensions.Contains(extension))
        {
            return Result.Failure<Guid>(
                new Error("Attachment.InvalidExtension", $"Định dạng tệp '{extension}' không được phép tải lên hệ thống vì lý do an toàn thông tin.", Domain.Enums.ErrorType.Validation));
        }

        if (request.FileSize <= 0 || request.FileSize > MaxFileSize)
        {
            return Result.Failure<Guid>(
                new Error("Attachment.FileTooLarge", "Kích thước tệp vượt quá giới hạn tối đa cho phép (25MB).", Domain.Enums.ErrorType.Validation));
        }

        var task = await _taskRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
        {
            return Result.Failure<Guid>(CommonErrors.NotFound);
        }

        var actorUserId = _currentUser?.UserId ?? request.UploadedBy;
        if (_projectAccessService is not null)
        {
            var accessResult = await _projectAccessService.EnsureMemberOrManagerAsync(
                task.ProjectId,
                actorUserId,
                cancellationToken);

            if (accessResult.IsFailure)
            {
                return Result.Failure<Guid>(accessResult.Error);
            }

            if (_currentUser is not null)
            {
                var permissions = await TaskPermissionGuard.EvaluateAsync(
                    task,
                    _currentUser,
                    _projectAccessService,
                    cancellationToken,
                    knownMemberOrManager: true);

                if (permissions.IsViewerOnly)
                {
                    return Result.Failure<Guid>(
                        TaskPermissionGuard.ViewerForbidden("tải tệp đính kèm lên công việc"));
                }

                if (!permissions.CanExecuteTask)
                {
                    return Result.Failure<Guid>(
                        TaskPermissionGuard.ExecuteTaskForbidden("tải tệp đính kèm lên công việc này"));
                }
            }
        }

        if (_projectRepository is not null)
        {
            var project = await _projectRepository.GetByIdAsync(task.ProjectId, cancellationToken);
            if (project is null || project.IsDeleted)
            {
                return Result.Failure<Guid>(CommonErrors.NotFound);
            }

            var isAdminOrManager =
                (_currentUser?.IsAdmin ?? false) ||
                (_projectAccessService is not null &&
                 await _projectAccessService.IsProjectManagerAsync(task.ProjectId, actorUserId, cancellationToken));

            var guardResult = ProjectGuard.EnsureAllowed(
                project,
                ProjectOperation.ModifyTask,
                isAdminOrManager);

            if (guardResult.IsFailure)
            {
                return Result.Failure<Guid>(guardResult.Error);
            }
        }

        var currentStorage = await _repository.GetTotalStorageByProjectIdAsync(task.ProjectId, cancellationToken);
        if (currentStorage + request.FileSize > MaxProjectStorage)
        {
            return Result.Failure<Guid>(
                new Error("Attachment.QuotaExceeded", "Dung lượng lưu trữ của dự án đã vượt quá hạn mức cho phép (500MB). Vui lòng dọn dẹp các tệp tin cũ trước khi tải thêm.", Domain.Enums.ErrorType.Validation));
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

        if (_publisher is not null && request.UploadedBy != Guid.Empty)
        {
            await _publisher.Publish(
                new TaskAttachmentAddedEvent(
                    task.Id,
                    task.ProjectId,
                    task.BoardId,
                    task.Title,
                    request.OriginalFileName,
                    request.UploadedBy),
                cancellationToken);
        }

        return Result.Success(
            attachment.Id);
    }
}