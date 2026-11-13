using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;

[AuthorizePermission(PermissionConstants.Task.Assign)]
public sealed record AssignTaskCommand(
    Guid TaskId,
    IReadOnlyCollection<Guid> EmployeeIds
) : IRequest<Result>;
