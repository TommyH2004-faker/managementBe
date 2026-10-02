using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachmentContentQuery;
public sealed record GetAttachmentContentQuery(
    Guid TaskId,
    Guid AttachmentId
) : IRequest<Result<AttachmentContentDto>>;

public sealed record AttachmentContentDto(
    Stream Content,
    string FileName,
    string ContentType);