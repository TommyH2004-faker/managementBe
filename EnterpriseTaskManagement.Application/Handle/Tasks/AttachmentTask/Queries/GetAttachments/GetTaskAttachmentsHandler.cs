using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachments;
public sealed class GetTaskAttachmentsHandler
    : IRequestHandler<
        GetTaskAttachmentsQuery,
        Result<IReadOnlyList<TaskAttachmentResponse>>>
{
    private readonly ITaskAttachmentRepository _repository;

    public GetTaskAttachmentsHandler(
        ITaskAttachmentRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<TaskAttachmentResponse>>>
        Handle(
            GetTaskAttachmentsQuery request,
            CancellationToken cancellationToken)
    {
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