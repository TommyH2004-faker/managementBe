using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;

public sealed record UpdateTaskResult(
    Guid TaskId,
    IReadOnlyList<string> Warnings,
    uint Version = 0);

[AuthorizePermission(PermissionConstants.Task.Update)]
public sealed record UpdateTaskCommand(
    Guid TaskId,
    string Title,
    string Description,
    TaskPriority Priority,
    DateTime? StartDate,
    DateTime? DueDate,
    uint? Version = null
) : IRequest<Result<UpdateTaskResult>>;
