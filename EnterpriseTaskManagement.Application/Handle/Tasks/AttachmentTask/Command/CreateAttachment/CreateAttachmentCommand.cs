using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.CreateAttachment;
public sealed record CreateAttachmentCommand(
    Guid TaskId,
    string FileName,
    string OriginalFileName,
    string ContentType,
    long FileSize,
    Stream FileStream,
    Guid UploadedBy
) : IRequest<Result<Guid>>;