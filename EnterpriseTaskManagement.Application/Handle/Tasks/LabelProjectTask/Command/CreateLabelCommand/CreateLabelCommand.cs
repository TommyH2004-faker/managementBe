using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.CreateLabelCommand;

[AuthorizePermission(PermissionConstants.Task.Create)]
public sealed record CreateLabelCommand(
    Guid ProjectId,
    string Name,
    string Color,
    string? Description
) : IRequest<Result<Guid>>;