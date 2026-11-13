using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.AddMember;

[AuthorizePermission(PermissionConstants.DepartmentMember.Add)]
public sealed record AddDepartmentMemberCommand(
    Guid DepartmentId,
    Guid UserId,
    DepartmentMemberRole Role = DepartmentMemberRole.Member)
    : IRequest<Result<DepartmentMemberResponse>>;

