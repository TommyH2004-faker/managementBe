using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Department.Commands.Create;

[AuthorizePermission(PermissionConstants.Department.Create)]
public sealed record CreateDepartmentCommand(
    string Code,
    string Name,
    string? Description,
    bool IsActive = true,
    Guid? ManagerUserId = null)
    : IRequest<Result<DepartmentResponse>>;
