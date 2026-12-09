using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachments;

public sealed class GetTaskAttachmentsHandler
    : IRequestHandler<
        GetTaskAttachmentsQuery,
        Result<IReadOnlyList<TaskAttachmentResponse>>>
{
    private readonly ITaskAttachmentRepository _repository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IProjectAccessService _projectAccessService;

    public GetTaskAttachmentsHandler(
        ITaskAttachmentRepository repository,
        ITaskItemRepository taskRepository,
        IProjectAccessService projectAccessService)
    {
        _repository = repository;
        _taskRepository = taskRepository;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result<IReadOnlyList<TaskAttachmentResponse>>>
        Handle(
            GetTaskAttachmentsQuery request,
            CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
        {
            return Result.Failure<IReadOnlyList<TaskAttachmentResponse>>(CommonErrors.NotFound);
        }

        var canAccess = await _projectAccessService.CanAccessAsync(
            task.ProjectId,
            ProjectAction.View,
            cancellationToken);

        if (!canAccess)
        {
            return Result.Failure<IReadOnlyList<TaskAttachmentResponse>>(new Error(
                "Project.AccessDenied",
                "Bạn không có quyền xem tệp đính kèm của công việc này.",
                ErrorType.Forbidden));
        }

        var attachments =
            await _repository.GetByTaskIdAsync(
                request.TaskId,
                cancellationToken);

        var response = attachments
            .Select(x => new TaskAttachmentResponse(
                x.Id,
                x.TaskId,
                x.FileName,
                x.OriginalFileName,
                x.FileUrl,
                x.ContentType,
                x.FileSize,
                x.UploadedBy,
                x.UploadedAt))
            .ToList();

        return Result.Success<
            IReadOnlyList<TaskAttachmentResponse>>(
                response);
    }
}
