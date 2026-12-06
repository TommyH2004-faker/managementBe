using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.Update;

[AuthorizePermission(PermissionConstants.Department.Update)]
public sealed record UpdateDepartmentCommand(
    Guid Id,
    string Code,
    string Name,
    bool IsActive,
    string? Description,
    Guid? ManagerId = null,
    DateTime? UpdatedAt = null,
    Guid? ManagerUserId = null,
    bool ClearManager = false)
    : IRequest<Result<DepartmentResponse>>;
