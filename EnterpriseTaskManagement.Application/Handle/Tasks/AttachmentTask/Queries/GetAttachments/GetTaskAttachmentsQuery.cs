using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachments;

public sealed record GetTaskAttachmentsQuery(
    Guid TaskId
) : IRequest<Result<IReadOnlyList<TaskAttachmentResponse>>>;