using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;

public sealed record AssignTaskCommand(
    Guid TaskId,
    IReadOnlyCollection<Guid> EmployeeIds
) : IRequest<Result>;