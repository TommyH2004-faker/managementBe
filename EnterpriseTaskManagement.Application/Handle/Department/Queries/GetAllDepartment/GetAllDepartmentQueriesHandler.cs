using System.Linq.Expressions;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;
using DepartmentEntity = EnterpriseTaskManagement.Domain.Entities.Organization.Department;
using DepartmentMemberEntity = EnterpriseTaskManagement.Domain.Entities.Organization.DepartmentMember;

namespace EnterpriseTaskManagement.Application.Handle.Department.Queries.GetAllDepartment;

public sealed class GetAllDepartmentQueriesHandler
    : IRequestHandler<GetAllDepartmentQueries, Result<PagedList<DepartmentResponse>>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDepartmentMemberRepository? _departmentMemberRepository;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserRepository? _userRepository;

    public GetAllDepartmentQueriesHandler(
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository? departmentMemberRepository = null,
        IEmployeeProfileRepository? employeeProfileRepository = null,
        ICurrentUser? currentUser = null,
        IUserRepository? userRepository = null)
    {
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _currentUser = currentUser;
        _userRepository = userRepository;
    }

    public async Task<Result<PagedList<DepartmentResponse>>> Handle(
        GetAllDepartmentQueries request,
        CancellationToken cancellationToken)
    {
        HashSet<Guid>? allowedDepartmentIds = null;

        if (_currentUser is null)
        {
            return Result.Failure<PagedList<DepartmentResponse>>(
                new Error(
                    "Department.Forbidden",
                    "Không thể xác định tài khoản hiện tại để áp dụng phạm vi phòng ban.",
                    ErrorType.Forbidden));
        }

        if (!_currentUser.IsAdmin)
        {
            if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
            {
                return Result.Failure<PagedList<DepartmentResponse>>(
                    new Error(
                        "Department.Forbidden",
                        "Tài khoản Nhân viên không có quyền truy cập danh mục quản lý Phòng ban.",
                        ErrorType.Forbidden));
            }

            var hasFullDirectoryAccess = await HasFullDepartmentDirectoryAccessAsync(actorUserId, cancellationToken);
            if (!hasFullDirectoryAccess)
            {
                allowedDepartmentIds = await ResolveManagedDepartmentIdsAsync(actorUserId, cancellationToken);
                if (allowedDepartmentIds.Count == 0)
                {
                    return Result.Failure<PagedList<DepartmentResponse>>(
                        new Error(
                            "Department.Forbidden",
                            "Tài khoản Nhân viên không có quyền truy cập danh mục quản lý Phòng ban.",
                            ErrorType.Forbidden));
                }
            }
        }
        if (request.PageNumber < 1)
        {
            return Result.Failure<PagedList<DepartmentResponse>>(
                new Error("InvalidPageNumber", "Số trang phải lớn hơn 0"));
        }

        if (request.PageSize < 1 || request.PageSize > 200)
        {
            return Result.Failure<PagedList<DepartmentResponse>>(
                new Error("InvalidPageSize", "Kích thước trang phải từ 1 đến 200"));
        }

        var skip = (request.PageNumber - 1) * request.PageSize;
        var take = request.PageSize;
        var predicate = BuildPredicate(request, allowedDepartmentIds);

        var totalCount = await _departmentRepository.CountAsync(predicate, cancellationToken);
        if (totalCount == 0)
        {
            return Result.Success(PagedList<DepartmentResponse>.Create(
                new List<DepartmentResponse>(),
                request.PageNumber,
                request.PageSize,
                0));
        }

        var orderBy = BuildOrderBy(request.SortBy);
        var ascending = !request.SortDescending;

        var departments = await _departmentRepository.GetPagedAsync(
            predicate,
            skip,
            take,
            orderBy,
            ascending,
            cancellationToken);

        IReadOnlyList<EmployeeResponseDto> allEmployees = Array.Empty<EmployeeResponseDto>();
        Dictionary<Guid, EmployeeResponseDto> employeesByUserId = new();
        if (_employeeProfileRepository is not null)
        {
            allEmployees = await _employeeProfileRepository.GetAllAsync(
                includeInactive: true,
                cancellationToken: cancellationToken) ?? Array.Empty<EmployeeResponseDto>();

            foreach (var emp in allEmployees)
            {
                if (emp.UserId != Guid.Empty && !employeesByUserId.ContainsKey(emp.UserId))
                {
                    employeesByUserId[emp.UserId] = emp;
                }
            }
        }

        var actorCandidateIds = new HashSet<Guid>();
        if (_currentUser?.UserId is Guid currentUid && currentUid != Guid.Empty)
        {
            actorCandidateIds.Add(currentUid);
            if (_currentUser.EmployeeId is Guid currentEmpId && currentEmpId != Guid.Empty)
                actorCandidateIds.Add(currentEmpId);
            if (employeesByUserId.TryGetValue(currentUid, out var currentEmp) && currentEmp.Id != Guid.Empty)
                actorCandidateIds.Add(currentEmp.Id);
        }

        var dtos = new List<DepartmentResponse>(departments.Count);
        foreach (var d in departments)
        {
            List<DepartmentMemberEntity>? activeMembers = null;
            var distinctMemberIds = new HashSet<Guid>();

            foreach (var emp in allEmployees.Where(e => e.IsActive && e.DepartmentId == d.Id && e.UserId != Guid.Empty))
            {
                distinctMemberIds.Add(emp.UserId);
            }

            if (_departmentMemberRepository is not null)
            {
                var members = await _departmentMemberRepository.GetMembersByDepartmentIdAsync(
                    d.Id,
                    cancellationToken) ?? new List<DepartmentMemberEntity>();
                activeMembers = members.Where(m => m.IsActive).ToList();
                foreach (var m in activeMembers.Where(m => m.UserId != Guid.Empty))
                {
                    distinctMemberIds.Add(m.UserId);
                }
            }

            var (effectiveManagerUserId, managerName, managerEmail) =
                DepartmentManagerSyncHelper.ResolveEffectiveManagerFromLoaded(
                    d,
                    activeMembers,
                    allEmployees,
                    employeesByUserId);

            if (effectiveManagerUserId.HasValue && effectiveManagerUserId.Value != Guid.Empty)
            {
                distinctMemberIds.Add(effectiveManagerUserId.Value);
            }

            var actorMember = actorCandidateIds.Count > 0 && activeMembers is not null
                ? activeMembers.FirstOrDefault(m => actorCandidateIds.Contains(m.UserId))
                : null;
            var isHead = actorCandidateIds.Count > 0 &&
                ((d.ManagerUserId.HasValue && actorCandidateIds.Contains(d.ManagerUserId.Value)) ||
                 actorMember?.Role == DepartmentMemberRole.Head);
            var isDeputy = !isHead && actorMember?.Role == DepartmentMemberRole.DeputyHead;
            var currentUserRole = isHead
                ? DepartmentMemberRole.Head.ToString()
                : isDeputy
                    ? DepartmentMemberRole.DeputyHead.ToString()
                    : actorMember is not null
                        ? DepartmentMemberRole.Member.ToString()
                        : null;
            var canCreateProject = (_currentUser?.IsAdmin ?? false) || isHead || isDeputy;

            dtos.Add(new DepartmentResponse(
                d.Id,
                d.Code,
                d.Name,
                d.IsActive,
                d.Description,
                effectiveManagerUserId,
                d.CreatedAt,
                d.UpdatedAt,
                managerName,
                managerEmail,
                distinctMemberIds.Count,
                currentUserRole,
                canCreateProject));
        }

        return Result.Success(PagedList<DepartmentResponse>.Create(
            dtos,
            request.PageNumber,
            request.PageSize,
            totalCount));
    }

    private async Task<HashSet<Guid>> ResolveManagedDepartmentIdsAsync(
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var managedIds = new HashSet<Guid>();

        var activeDepts = await _departmentRepository.GetPagedAsync(
            d => d.IsActive,
            0,
            500,
            d => d.Name,
            true,
            cancellationToken) ?? new List<DepartmentEntity>();

        if (activeDepts.Count == 0)
            return managedIds;

        var actorEmployees = _employeeProfileRepository is not null
            ? (await _employeeProfileRepository.GetAllAsync(includeInactive: false, cancellationToken: cancellationToken)
               ?? Array.Empty<EmployeeResponseDto>())
                .Where(e => e.IsActive && (e.UserId == actorUserId || e.Id == actorUserId))
                .ToList()
            : new List<EmployeeResponseDto>();

        var candidateIds = new HashSet<Guid> { actorUserId };
        foreach (var emp in actorEmployees)
        {
            candidateIds.Add(emp.Id);
            if (emp.UserId != Guid.Empty)
                candidateIds.Add(emp.UserId);
        }

        foreach (var dept in activeDepts)
        {
            if (dept.ManagerUserId.HasValue && candidateIds.Contains(dept.ManagerUserId.Value))
            {
                managedIds.Add(dept.Id);
                continue;
            }

            if (_departmentMemberRepository is not null)
            {
                var member = await _departmentMemberRepository.GetMemberAsync(dept.Id, actorUserId, cancellationToken);
                if (member is { IsActive: true })
                {
                    managedIds.Add(dept.Id);
                }
            }
        }

        return managedIds;
    }

    private async Task<bool> HasFullDepartmentDirectoryAccessAsync(
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        if (_userRepository is not null)
        {
            var actorUser = await _userRepository.GetByIdWithRolesAndPermissionsAsync(
                actorUserId,
                cancellationToken);

            if (actorUser is not null)
            {
                var hasHrRole = actorUser.UserRoles.Any(ur =>
                    ur.Role is not null &&
                    string.Equals(ur.Role.Code.Value, "HR", StringComparison.OrdinalIgnoreCase));

                if (hasHrRole)
                    return true;

                var hasDirectoryPerm = actorUser.UserRoles
                    .Where(ur => ur.Role is not null)
                    .SelectMany(ur => ur.Role!.RolePermissions)
                    .Where(rp => rp.Permission is not null)
                    .Select(rp => rp.Permission!.Code.Value)
                    .Any(code =>
                        string.Equals(code, PermissionConstants.Employee.Create, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(code, PermissionConstants.Employee.Update, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(code, PermissionConstants.Department.Create, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(code, PermissionConstants.Department.Update, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(code, PermissionConstants.Department.Delete, StringComparison.OrdinalIgnoreCase));

                if (hasDirectoryPerm)
                    return true;
            }
        }

        if (_employeeProfileRepository is not null)
        {
            var profile = await _employeeProfileRepository.GetByUserIdAsync(
                actorUserId,
                cancellationToken);

            if (profile is { IsActive: true } && profile.DepartmentId != Guid.Empty)
            {
                var dept = await _departmentRepository.GetByIdAsync(
                    profile.DepartmentId,
                    cancellationToken);

                if (dept is { IsActive: true } &&
                    string.Equals(dept.Code, "HR", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static Expression<Func<DepartmentEntity, bool>> BuildPredicate(
        GetAllDepartmentQueries request,
        HashSet<Guid>? allowedDepartmentIds = null)
    {
        var code = request.Code?.Trim().ToLower();
        var name = request.Name?.Trim().ToLower();
        var description = request.Description?.Trim().ToLower();

        return d =>
            (allowedDepartmentIds == null || allowedDepartmentIds.Contains(d.Id)) &&
            (string.IsNullOrWhiteSpace(code) || d.Code.ToLower().Contains(code)) &&
            (string.IsNullOrWhiteSpace(name) || d.Name.ToLower().Contains(name)) &&
            (string.IsNullOrWhiteSpace(description) || d.Description.ToLower().Contains(description)) &&
            (!request.ManagerId.HasValue || d.ManagerUserId == request.ManagerId) &&
            (!request.IsActive.HasValue || d.IsActive == request.IsActive.Value) &&
            (!request.CreatedAt.HasValue || d.CreatedAt.Date >= request.CreatedAt.Value.Date) &&
            (!request.UpdatedAt.HasValue || (d.UpdatedAt.HasValue && d.UpdatedAt.Value.Date >= request.UpdatedAt.Value.Date));
    }

    private static Expression<Func<DepartmentEntity, object>> BuildOrderBy(string? sortBy)
    {
        return sortBy?.Trim().ToLower() switch
        {
            "name" => d => d.Name,
            "code" => d => d.Code,
            "createdat" => d => d.CreatedAt,
            "updatedat" => d => d.UpdatedAt ?? DateTime.MinValue,
            "status" => d => d.IsActive,
            _ => d => d.Name
        };
    }
}
