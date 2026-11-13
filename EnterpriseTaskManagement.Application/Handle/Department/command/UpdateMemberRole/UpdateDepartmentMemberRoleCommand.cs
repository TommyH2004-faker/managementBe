using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.UpdateMemberRole;

[AuthorizePermission(PermissionConstants.DepartmentMember.ChangeRole)]
public sealed record UpdateDepartmentMemberRoleCommand(
    Guid DepartmentId,
    Guid UserId,
    DepartmentMemberRole NewRole)
    : IRequest<Result>;

