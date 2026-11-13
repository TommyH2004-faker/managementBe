using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.DeleteTask;

[AuthorizePermission(PermissionConstants.Task.Delete)]
public record DeleteTaskCommand(
    Guid TaskId
) : IRequest<Result>;
