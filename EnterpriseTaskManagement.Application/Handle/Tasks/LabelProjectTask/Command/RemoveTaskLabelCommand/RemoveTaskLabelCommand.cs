using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.RemoveTaskLabelCommand;

public sealed record RemoveTaskLabelCommand(
    Guid TaskId,
    Guid LabelId
) : IRequest<Result>;