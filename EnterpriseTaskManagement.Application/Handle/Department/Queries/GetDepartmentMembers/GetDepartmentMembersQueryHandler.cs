using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.Queries.GetDepartmentMembers;

public sealed class GetDepartmentMembersQueryHandler
    : IRequestHandler<GetDepartmentMembersQuery, Result<List<DepartmentMemberResponse>>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDepartmentMemberRepository _departmentMemberRepository;
    private readonly IDepartmentAccessService _departmentAccessService;
    public GetDepartmentMembersQueryHandler(
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository departmentMemberRepository,
        IDepartmentAccessService departmentAccessService)
    {
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _departmentAccessService = departmentAccessService;
    }

    public async Task<Result<List<DepartmentMemberResponse>>> Handle(
        GetDepartmentMembersQuery request,
        CancellationToken cancellationToken)
    {
        var canView = await _departmentAccessService.CanViewDepartmentAsync(
            request.DepartmentId,
            cancellationToken);

        if (!canView)
        {
            return Result.Failure<List<DepartmentMemberResponse>>(DepartmentMemberErrors.NotAuthorized);
        }

        var department = await _departmentRepository.GetByIdAsync(
            request.DepartmentId,
            cancellationToken);

        if (department is null)
        {
            return Result.Failure<List<DepartmentMemberResponse>>(DepartmentError.NotFound);
        }

        var members = await _departmentMemberRepository.GetMembersByDepartmentIdAsync(
            request.DepartmentId,
            cancellationToken);

        Guid? effectiveHeadUserId = department.ManagerUserId;
        if (!effectiveHeadUserId.HasValue || effectiveHeadUserId.Value == Guid.Empty)
        {
            effectiveHeadUserId = members
                .FirstOrDefault(m => m.IsActive && m.Role == DepartmentMemberRole.Head)
                ?.UserId;
        }
        var response = members.Select(m =>
        {
            var emp = m.User?.EmployeeProfile;
            var displayRole = (effectiveHeadUserId.HasValue && m.UserId == effectiveHeadUserId.Value)
                ? DepartmentMemberRole.Head
                : m.Role;
            return new DepartmentMemberResponse
            {
                Id = m.Id,
                DepartmentId = m.DepartmentId,
                UserId = m.UserId,
                EmployeeCode = emp?.EmployeeCode ?? string.Empty,
                FullName = emp?.FullName ?? (m.User != null ? $"{m.User.FirstName} {m.User.LastName}".Trim() : string.Empty),
                Email = emp?.Email ?? m.User?.Email?.Value ?? string.Empty,
                AvatarUrl = m.User?.AvatarUrl,
                Role = displayRole,
                RoleName = GetRoleDisplayName(displayRole),
                PositionName = emp?.Position?.Name,
                JoinedDate = m.JoinedDate,
                LeftDate = m.LeftDate,
                IsActive = m.IsActive
            };
        })
        .OrderBy(r => r.Role)
        .ThenBy(r => r.FullName)
        .ToList();

        return Result.Success(response);
    }

    private static string GetRoleDisplayName(DepartmentMemberRole role) => role switch
    {
        DepartmentMemberRole.Head => "Trưởng phòng",
        DepartmentMemberRole.DeputyHead => "Phó phòng",
        DepartmentMemberRole.Member => "Thành viên",
        _ => role.ToString()
    };
}
