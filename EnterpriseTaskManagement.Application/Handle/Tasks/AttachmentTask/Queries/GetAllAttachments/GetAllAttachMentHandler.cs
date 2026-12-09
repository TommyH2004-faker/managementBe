using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAllAttachments;

public sealed class GetAllAttachmentsQueryHandler
    : IRequestHandler<GetAllAttachmentsQuery, Result<PagedList<TaskAttachmentResponse>>>
{
    private readonly ITaskAttachmentRepository _attachmentRepository;

    public GetAllAttachmentsQueryHandler(ITaskAttachmentRepository attachmentRepository)
    {
        _attachmentRepository = attachmentRepository;
    }

    public async Task<Result<PagedList<TaskAttachmentResponse>>> Handle(
        GetAllAttachmentsQuery request,
        CancellationToken cancellationToken)
    {
        var sortBy = request.SortBy.ToLowerInvariant() switch
        {
            "filename" => AttachmentSortBy.OriginalFileName,
            "filesize" => AttachmentSortBy.FileSize,
            _ => AttachmentSortBy.UploadedAt
        };

        var filter = new AttachmentFilter(
            Keyword: request.Keyword?.Trim(),
            TaskId: request.TaskId,
            UploadedBy: request.UploadedBy,
            ContentType: request.ContentType?.Trim(),
            UploadedFrom: request.UploadedFrom,
            UploadedTo: request.UploadedTo,
            SortBy: sortBy,
            Descending: request.Descending,
            PageNumber: request.PageNumber,
            PageSize: request.PageSize,
            ProjectId: request.ProjectId);

        var paged = await _attachmentRepository.GetPagedAsync(filter, cancellationToken);

        return Result.Success(paged);
    }
}