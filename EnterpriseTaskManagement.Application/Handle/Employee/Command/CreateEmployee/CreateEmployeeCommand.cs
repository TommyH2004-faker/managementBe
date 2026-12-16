using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.CreateEmployee;
[AuthorizePermission(PermissionConstants.Employee.Create)]
public sealed record CreateEmployeeCommand(
    string EmployeeCode,
    string FullName,
    string Email,
    Guid DepartmentId,
    Guid PositionId,
    DateTime? JoinedDate = null,
    Guid? PendingUserId = null): IRequest<Result<CreateEmployeeResponse>>;