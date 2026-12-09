using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAllAttachments;

public sealed record GetAllAttachmentsQuery(
    string? Keyword,
    Guid? TaskId,
    Guid? UploadedBy,
    string? ContentType,
    DateTime? UploadedFrom,
    DateTime? UploadedTo,
    string SortBy = "uploadedAt",   // uploadedAt | fileName | fileSize
    bool Descending = true,
    int PageNumber = 1,
    int PageSize = 20,
    Guid? ProjectId = null)
    : IRequest<Result<PagedList<TaskAttachmentResponse>>>;
