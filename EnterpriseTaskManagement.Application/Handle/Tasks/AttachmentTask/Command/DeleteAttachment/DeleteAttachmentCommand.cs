using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.DeleteAttachment;
public sealed record DeleteAttachmentCommand(
    Guid Id
) : IRequest<Result>;