using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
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
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;

    public DeleteAttachmentHandler(
        ITaskAttachmentRepository repository,
        IFileStorageService fileStorage,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ILogger<DeleteAttachmentHandler> logger,
        ITaskItemRepository taskRepository,
        ICurrentUser currentUser,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService)
    {
        _repository = repository;
        _fileStorage = fileStorage;
        _unitOfWork = unitOfWork;
        _activity = activity;
        _logger = logger;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        DeleteAttachmentCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value == Guid.Empty)
        {
            return Result.Failure(new Error(
                "Auth.Unauthorized",
                "Vui lòng đăng nhập để thực hiện thao tác này.",
                ErrorType.Unauthorized));
        }

        var currentUserId = _currentUser.UserId.Value;

        var attachment = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (attachment is null)
            return Result.Failure(CommonErrors.NotFound);

        var task = await _taskRepository.GetByIdAsync(attachment.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure(CommonErrors.NotFound);

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(
            task.ProjectId,
            currentUserId,
            cancellationToken);

        if (memberCheck.IsFailure)
            return memberCheck;

        var project = await _projectRepository.GetByIdAsync(task.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure(CommonErrors.NotFound);

        var isManager = await _projectAccessService.IsProjectManagerAsync(
            task.ProjectId,
            currentUserId,
            cancellationToken);
        var isAdminOrManager = _currentUser.IsAdmin || isManager;

        var guardResult = ProjectGuard.EnsureAllowed(
            project,
            ProjectOperation.ModifyTask,
            isAdminOrManager);

        if (guardResult.IsFailure)
            return guardResult;

        var isUploader = attachment.UploadedBy == currentUserId;
        if (!isUploader && !isAdminOrManager)
        {
            return Result.Failure(new Error(
                "Attachment.DeleteForbidden",
                "Chỉ người tải lên tệp, Quản lý dự án hoặc Quản trị viên mới có quyền xóa tệp đính kèm.",
                ErrorType.Forbidden));
        }

        // Lấy publicId trước khi entity bị đánh dấu xóa
        var publicId = attachment.FileName;

        var result = attachment.Delete();

        if (result.IsFailure)
            return result;

        await _activity.RecordAsync(
            ActivityType.AttachmentDeleted,
            attachment.TaskId,
            $"Đã xoá tệp '{attachment.OriginalFileName}'",
            cancellationToken: cancellationToken);

        // Lưu DB trước. Nếu bước này lỗi thì file trên Cloudinary vẫn còn nguyên,
        // không bị mất file mà DB vẫn tham chiếu tới.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
