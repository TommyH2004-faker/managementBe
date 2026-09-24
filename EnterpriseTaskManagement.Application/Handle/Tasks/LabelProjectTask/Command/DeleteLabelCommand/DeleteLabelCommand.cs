using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.DeleteLabelCommand;
public sealed record DeleteLabelCommand(
    Guid Id
) : IRequest<Result>;