using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.RemoveMember;

[AuthorizePermission(PermissionConstants.DepartmentMember.Remove)]
public sealed record RemoveDepartmentMemberCommand(
    Guid DepartmentId,
    Guid UserId)
    : IRequest<Result>;

