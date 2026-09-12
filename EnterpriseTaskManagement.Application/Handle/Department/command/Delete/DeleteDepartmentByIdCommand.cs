using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.Delete
{
    [AuthorizePermission(PermissionConstants.Department.Delete)]
    public sealed record DeleteDepartmentByIdCommand(Guid Id)
        : IRequest<Result<bool>> ; 
}