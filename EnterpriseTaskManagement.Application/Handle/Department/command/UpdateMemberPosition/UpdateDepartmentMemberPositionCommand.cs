using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.UpdateMemberPosition;

[AuthorizePermission(PermissionConstants.Employee.Update)]
public sealed record UpdateDepartmentMemberPositionCommand(
    Guid DepartmentId,
    Guid UserId,
    Guid PositionId) : IRequest<Result>;
