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

        var validMembers = members
            .Where(m =>
            {
                if (m.User is { IsDeleted: true })
                    return false;

                var emp = m.User?.EmployeeProfile;
                if (emp is not null)
                {
                    if (emp.IsDeleted)
                        return false;
                    if (emp.DepartmentId != Guid.Empty && emp.DepartmentId != request.DepartmentId)
                        return false;
                }

                return true;
            })
            .ToList();

        Guid? effectiveHeadUserId = department.ManagerUserId;
        if (!effectiveHeadUserId.HasValue || effectiveHeadUserId.Value == Guid.Empty)
        {
            effectiveHeadUserId = validMembers
                .FirstOrDefault(m => m.IsActive && m.Role == DepartmentMemberRole.Head)
                ?.UserId;
        }
        var response = validMembers.Select(m =>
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
                EmployeeId = emp?.Id,
                EmployeeCode = emp?.EmployeeCode ?? string.Empty,
                FullName = emp?.FullName ?? (m.User != null ? $"{m.User.FirstName} {m.User.LastName}".Trim() : string.Empty),
                Email = emp?.Email ?? m.User?.Email?.Value ?? string.Empty,
                AvatarUrl = m.User?.AvatarUrl,
                Role = displayRole,
                RoleName = GetRoleDisplayName(displayRole),
                PositionId = emp?.PositionId,
                PositionCode = emp?.Position?.Code,
                PositionName = emp?.Position?.Name,
                UserStatus = m.User?.Status.ToString() ?? "Active",
                JoinedDate = emp?.JoinedDate ?? m.JoinedDate,
                LeftDate = m.LeftDate,
                IsActive = emp?.IsActive ?? m.IsActive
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
