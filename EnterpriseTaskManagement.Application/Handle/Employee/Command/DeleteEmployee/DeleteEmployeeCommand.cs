using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
using EnterpriseTaskManagement.Application.Common.Authorization;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.DeleteEmployee;
[AuthorizePermission(PermissionConstants.Employee.Delete)]
public sealed record DeleteEmployeeCommand(Guid EmployeeId) : IRequest<Result>;