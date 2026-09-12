using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;



namespace EnterpriseTaskManagement.Application.Features.Department.Commands.Create;
// permission: department.create
[AuthorizePermission(PermissionConstants.Department.Create)]
public sealed record CreateDepartmentCommand(
    string Code,
    string Name,
    string? Description,
    bool IsActive)
    : IRequest<Result<DepartmentResponse>>;