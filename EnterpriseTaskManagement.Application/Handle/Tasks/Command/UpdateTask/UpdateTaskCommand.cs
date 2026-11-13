using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;

[AuthorizePermission(PermissionConstants.Task.Update)]
public sealed record UpdateTaskCommand(
    Guid TaskId,
    string Title,
    string Description,
    TaskPriority Priority,
    DateTime? StartDate,
    DateTime? DueDate
) : IRequest<Result>;
