using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.Queries.GetDepartmentMembers;

[AuthorizePermission(PermissionConstants.DepartmentMember.View)]
public sealed record GetDepartmentMembersQuery(Guid DepartmentId)
    : IRequest<Result<List<DepartmentMemberResponse>>>;

