using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.AssignTaskLabelCommand;
public sealed record AssignTaskLabelCommand(
    Guid TaskId,
    Guid LabelId
) : IRequest<Result<Guid>>;