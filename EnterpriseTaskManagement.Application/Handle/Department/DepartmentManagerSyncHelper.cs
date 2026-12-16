using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using DepartmentEntity = EnterpriseTaskManagement.Domain.Entities.Organization.Department;
using DepartmentMemberEntity = EnterpriseTaskManagement.Domain.Entities.Organization.DepartmentMember;
using PositionEntity = EnterpriseTaskManagement.Domain.Entities.Organization.Position;

namespace EnterpriseTaskManagement.Application.Handle.Department;

public sealed record EmployeeManagementScope(
    bool HasFullAccess,
    HashSet<Guid> ManagedDepartmentIds)
{
    public bool CanManageAnyDepartment => HasFullAccess || ManagedDepartmentIds.Count > 0;

    public bool CanManageDepartment(Guid departmentId) =>
        HasFullAccess || (departmentId != Guid.Empty && ManagedDepartmentIds.Contains(departmentId));
}

public static class DepartmentManagerSyncHelper
{
    private static readonly HashSet<string> ExactManagerCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "MANAGER",
        "HEAD",
        "DEPT_HEAD",
        "DEPARTMENT_HEAD",
        "DEPARTMENT_MANAGER",
        "TRUONG_PHONG",
        "TRUONGPHONG",
        "QUAN_LY",
        "QUANLY",
        "TP"
    };

    private static readonly HashSet<string> ExactDeputyCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "DEPUTY_MANAGER",
        "DEPUTY_HEAD",
        "VICE_MANAGER",
        "ASSISTANT_MANAGER",
        "PHO_PHONG",
        "PHOPHONG",
        "PP"
    };

    private static readonly HashSet<string> PreferredStaffCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "STAFF",
        "EMPLOYEE",
        "MEMBER",
        "SPECIALIST",
        "NHAN_VIEN",
        "NHANVIEN",
        "CHUYEN_VIEN",
        "DEV",
        "DEVELOPER"
    };

    /// <summary>
    /// Nhận diện chức vụ Quản lý / Trưởng phòng (loại trừ Phó phòng / Trợ lý).
    /// </summary>
    public static bool IsManagerPosition(string? positionCode, string? positionName)
    {
        var code = (positionCode ?? string.Empty).Trim();
        var name = (positionName ?? string.Empty).Trim();
        var combinedLower = $"{code} {name}".ToLowerInvariant();

        if (combinedLower.Contains("deputy") ||
            combinedLower.Contains("vice") ||
            combinedLower.Contains("assistant") ||
            combinedLower.Contains("sub") ||
            combinedLower.Contains("phó") ||
            combinedLower.Contains("pho ") ||
            combinedLower.Contains("trợ lý"))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(code))
        {
            if (ExactManagerCodes.Contains(code) ||
                code.StartsWith("MANAGER_", StringComparison.OrdinalIgnoreCase) ||
                code.StartsWith("HEAD_", StringComparison.OrdinalIgnoreCase) ||
                code.StartsWith("TRUONG_PHONG", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        if (!string.IsNullOrEmpty(name))
        {
            var nameLower = name.ToLowerInvariant();
            if (nameLower == "manager" ||
                nameLower == "quản lý" ||
                nameLower == "trưởng phòng" ||
                nameLower == "trưởng bộ phận" ||
                nameLower.Contains("trưởng phòng") ||
                nameLower.Contains("quản lý phòng") ||
                nameLower.Contains("department manager") ||
                nameLower.Contains("department head"))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Nhận diện chức vụ cấp Quản lý / Leader đủ điều kiện làm Quản lý dự án (PM) trong phòng ban chủ quản.
    /// </summary>
    public static bool IsEligibleProjectManagerPosition(string? positionCode, string? positionName)
    {
        if (IsManagerPosition(positionCode, positionName))
            return true;

        var code = (positionCode ?? string.Empty).Trim().ToUpperInvariant();
        var name = (positionName ?? string.Empty).Trim().ToLowerInvariant();
        var combinedLower = $"{code.ToLowerInvariant()} {name}";

        if (combinedLower.Contains("intern") ||
            combinedLower.Contains("thực tập") ||
            combinedLower.Contains("assistant") ||
            combinedLower.Contains("trợ lý"))
        {
            return false;
        }

        return code is "LEADER" or "TEAM_LEAD" or "TECH_LEAD" or "PM" or "PROJECT_MANAGER" ||
               code.StartsWith("LEAD_", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("leader") ||
               name.Contains("team lead") ||
               name.Contains("tech lead") ||
               name.Contains("trưởng nhóm") ||
               name.Contains("quản lý dự án") ||
               name.Contains("project manager");
    }

    /// <summary>
    /// Nhận diện chức vụ Phó phòng / Deputy Manager.
    /// </summary>
    public static bool IsDeputyManagerPosition(string? positionCode, string? positionName)
    {
        var code = (positionCode ?? string.Empty).Trim();
        var name = (positionName ?? string.Empty).Trim();
        var nameLower = name.ToLowerInvariant();

        if (!string.IsNullOrEmpty(code) &&
            (ExactDeputyCodes.Contains(code) ||
             code.StartsWith("DEPUTY_", StringComparison.OrdinalIgnoreCase) ||
             code.StartsWith("PHO_PHONG", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return nameLower == "phó phòng" ||
               nameLower == "phó trưởng phòng" ||
               nameLower == "deputy manager" ||
               nameLower == "deputy head" ||
               nameLower == "vice manager" ||
               nameLower.Contains("phó phòng") ||
               nameLower.Contains("phó trưởng phòng");
    }

    /// <summary>
    /// Ánh xạ vai trò phòng ban tương ứng từ Chức vụ (Position) của bảng Nhân viên.
    /// </summary>
    public static DepartmentMemberRole MapPositionToDepartmentRole(string? positionCode, string? positionName)
    {
        if (IsManagerPosition(positionCode, positionName))
            return DepartmentMemberRole.Head;
        if (IsDeputyManagerPosition(positionCode, positionName))
            return DepartmentMemberRole.DeputyHead;
        return DepartmentMemberRole.Member;
    }

    /// <summary>
    /// Giải quyết PositionId tương ứng trong bảng Positions khi đổi vai trò ở Phòng ban (đảm bảo đồng bộ 100% cùng transaction):
    /// - Head (Trưởng phòng) -> Chức vụ Manager / Trưởng phòng
    /// - DeputyHead (Phó phòng) -> Chức vụ Phó phòng / Deputy Manager
    /// - Member (Thành viên) -> Nếu chức vụ hiện tại đang là Manager/Deputy thì hạ về chức vụ Nhân viên chuẩn; nếu đã là chức vụ chuyên môn thường (Dev/QA/Intern...) thì giữ nguyên.
    /// </summary>
    public static async Task<Guid?> ResolvePositionIdForDepartmentRoleAsync(
        DepartmentMemberRole targetRole,
        Guid? currentPositionId,
        IPositionRepository? positionRepository,
        CancellationToken cancellationToken)
    {
        if (positionRepository is null)
            return null;

        var allPositions = (await positionRepository.GetAllAsync(includeInactive: false, cancellationToken))?.ToList()
            ?? new List<PositionEntity>();

        if (targetRole == DepartmentMemberRole.Head)
        {
            var managerPos = allPositions
                .OrderByDescending(p => string.Equals(p.Code, "MANAGER", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(p => string.Equals(p.Code, "TRUONG_PHONG", StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault(p => IsManagerPosition(p.Code, p.Name));

            if (managerPos is not null)
                return managerPos.Id;

            var createdMgr = PositionEntity.Create("MANAGER", "Quản lý", "Quản lý / Trưởng phòng ban");
            if (createdMgr.IsSuccess && createdMgr.Value is not null)
            {
                positionRepository.Add(createdMgr.Value);
                return createdMgr.Value.Id;
            }

            return currentPositionId;
        }

        if (targetRole == DepartmentMemberRole.DeputyHead)
        {
            var deputyPos = allPositions
                .OrderByDescending(p => string.Equals(p.Code, "DEPUTY_MANAGER", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(p => string.Equals(p.Code, "PHO_PHONG", StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault(p => IsDeputyManagerPosition(p.Code, p.Name));

            if (deputyPos is not null)
                return deputyPos.Id;

            var createdDeputy = PositionEntity.Create("PHO_PHONG", "Phó phòng", "Phó trưởng phòng ban");
            if (createdDeputy.IsSuccess && createdDeputy.Value is not null)
            {
                positionRepository.Add(createdDeputy.Value);
                return createdDeputy.Value.Id;
            }

            return currentPositionId;
        }

        // targetRole == Member: Nếu chức vụ hiện tại KHÔNG phải Manager/Deputy thì giữ nguyên chuyên môn hiện tại
        if (currentPositionId.HasValue && currentPositionId.Value != Guid.Empty)
        {
            var currentPos = allPositions.FirstOrDefault(p => p.Id == currentPositionId.Value)
                ?? await positionRepository.GetByIdAsync(currentPositionId.Value, cancellationToken);

            if (currentPos is not null &&
                !IsManagerPosition(currentPos.Code, currentPos.Name) &&
                !IsDeputyManagerPosition(currentPos.Code, currentPos.Name))
            {
                return currentPos.Id;
            }
        }

        // Nếu đang giữ chức vụ Manager/Deputy mà bị hạ về Thành viên -> gán chức vụ Nhân viên chuẩn (tránh gán nhầm Thực tập sinh nếu có chức vụ Nhân viên)
        var nonLeadershipPositions = allPositions
            .Where(p => !IsManagerPosition(p.Code, p.Name) && !IsDeputyManagerPosition(p.Code, p.Name))
            .ToList();

        var preferredMemberPos = nonLeadershipPositions
            .OrderByDescending(p => PreferredStaffCodes.Contains(p.Code))
            .ThenBy(p => p.Code.Contains("INTERN", StringComparison.OrdinalIgnoreCase) ||
                        p.Name.Contains("thực tập", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            .FirstOrDefault();

        if (preferredMemberPos is not null)
            return preferredMemberPos.Id;

        var createdStaff = PositionEntity.Create("STAFF", "Nhân viên", "Nhân viên chuyên môn thuộc phòng ban");
        if (createdStaff.IsSuccess && createdStaff.Value is not null)
        {
            positionRepository.Add(createdStaff.Value);
            return createdStaff.Value.Id;
        }

        return currentPositionId;
    }

    /// <summary>
    /// Đồng bộ trực tiếp hồ sơ EmployeeProfile (cả DepartmentId và PositionId) khi thêm/đổi vai trò thành viên trong Phòng ban.
    /// Chạy chung trong cùng 1 UnitOfWork.SaveChangesAsync() để đảm bảo tính nguyên tử (Transaction).
    /// </summary>
    public static async Task SyncEmployeeProfileForDepartmentRoleAsync(
        Guid userId,
        Guid targetDepartmentId,
        DepartmentMemberRole targetRole,
        IEmployeeProfileRepository? employeeRepository,
        IPositionRepository? positionRepository,
        IDepartmentMemberRepository? memberRepository,
        CancellationToken cancellationToken)
    {
        if (employeeRepository is null || userId == Guid.Empty)
            return;

        var snapshot = await employeeRepository.GetByUserIdAsync(userId, cancellationToken);
        if (snapshot is null)
            return;

        var trackedProfile = await employeeRepository.GetByIdForUpdateAsync(snapshot.Id, cancellationToken);
        if (trackedProfile is null)
            return;

        if (targetDepartmentId != Guid.Empty && trackedProfile.DepartmentId != targetDepartmentId)
        {
            var oldDeptId = trackedProfile.DepartmentId;
            var deptMoveRes = trackedProfile.ChangeDepartment(targetDepartmentId);
            if (deptMoveRes.IsSuccess && memberRepository is not null && oldDeptId != Guid.Empty && oldDeptId != targetDepartmentId)
            {
                var oldMember = await memberRepository.GetMemberAsync(oldDeptId, userId, cancellationToken);
                if (oldMember is not null && oldMember.IsActive)
                {
                    oldMember.Remove();
                    memberRepository.Update(oldMember);
                }
            }
        }

        var desiredPositionId = await ResolvePositionIdForDepartmentRoleAsync(
            targetRole,
            trackedProfile.PositionId,
            positionRepository,
            cancellationToken);

        if (desiredPositionId.HasValue &&
            desiredPositionId.Value != Guid.Empty &&
            trackedProfile.PositionId != desiredPositionId.Value)
        {
            trackedProfile.ChangePosition(desiredPositionId.Value);
        }
    }

    /// <summary>
    /// Xác định Quản lý thực tế của phòng ban theo thứ tự ưu tiên:
    /// 1) Department.ManagerUserId
    /// 2) Thành viên active có vai trò Head trong DepartmentMembers
    /// 3) Nhân viên active thuộc phòng ban có chức vụ Manager / Trưởng phòng trong EmployeeProfiles
    /// </summary>
    public static (Guid? ManagerUserId, string? ManagerName, string? ManagerEmail) ResolveEffectiveManagerFromLoaded(
        DepartmentEntity department,
        IReadOnlyCollection<DepartmentMemberEntity>? departmentMembers,
        IReadOnlyCollection<EmployeeResponseDto>? allEmployees,
        IReadOnlyDictionary<Guid, EmployeeResponseDto>? employeesByUserId)
    {
        Guid? resolvedUserId = null;

        if (department.ManagerUserId.HasValue && department.ManagerUserId.Value != Guid.Empty)
        {
            if (employeesByUserId is null ||
                !employeesByUserId.TryGetValue(department.ManagerUserId.Value, out var mgrEmp) ||
                mgrEmp.IsActive)
            {
                resolvedUserId = department.ManagerUserId.Value;
            }
        }

        if ((!resolvedUserId.HasValue || resolvedUserId.Value == Guid.Empty) && departmentMembers is not null)
        {
            var activeHead = departmentMembers
                .FirstOrDefault(m => m.IsActive && m.Role == DepartmentMemberRole.Head);
            if (activeHead is not null && activeHead.UserId != Guid.Empty)
            {
                resolvedUserId = activeHead.UserId;
            }
        }

        if ((!resolvedUserId.HasValue || resolvedUserId.Value == Guid.Empty) && allEmployees is not null)
        {
            var managerByPosition = allEmployees.FirstOrDefault(emp =>
                emp.IsActive &&
                emp.UserId != Guid.Empty &&
                emp.DepartmentId == department.Id &&
                IsManagerPosition(emp.PositionCode, emp.PositionName));

            if (managerByPosition is not null)
            {
                resolvedUserId = managerByPosition.UserId;
            }
        }

        string? managerName = null;
        string? managerEmail = null;
        if (resolvedUserId.HasValue &&
            employeesByUserId is not null &&
            employeesByUserId.TryGetValue(resolvedUserId.Value, out var info))
        {
            managerName = info.FullName;
            managerEmail = info.Email;
        }

        return (resolvedUserId, managerName, managerEmail);
    }

    public static async Task<(Guid? ExistingManagerUserId, string? ExistingManagerName)> GetExistingDepartmentManagerAsync(
        DepartmentEntity department,
        IDepartmentMemberRepository? memberRepository,
        IEmployeeProfileRepository? employeeRepository,
        CancellationToken cancellationToken)
    {
        var allEmployees = employeeRepository is not null
            ? (await employeeRepository.GetAllAsync(includeInactive: true, cancellationToken: cancellationToken)) ?? Array.Empty<EmployeeResponseDto>()
            : Array.Empty<EmployeeResponseDto>();

        var employeesByUserId = allEmployees
            .Where(e => e.UserId != Guid.Empty)
            .GroupBy(e => e.UserId)
            .ToDictionary(g => g.Key, g => g.First());

        var members = memberRepository is not null
            ? (await memberRepository.GetMembersByDepartmentIdAsync(department.Id, cancellationToken)) ?? new List<DepartmentMemberEntity>()
            : new List<DepartmentMemberEntity>();

        var resolved = ResolveEffectiveManagerFromLoaded(department, members, allEmployees, employeesByUserId);
        return (resolved.ManagerUserId, resolved.ManagerName);
    }

    public static async Task<Result> EnsureUserNotManagingAnotherDepartmentAsync(
        Guid candidateUserId,
        Guid currentDepartmentId,
        IDepartmentRepository? departmentRepository,
        IDepartmentMemberRepository? memberRepository,
        IEmployeeProfileRepository? employeeRepository,
        CancellationToken cancellationToken)
    {
        if (candidateUserId == Guid.Empty || departmentRepository is null)
        {
            return Result.Success();
        }

        var otherActiveDepts = await departmentRepository.GetPagedAsync(
            d => d.IsActive && d.Id != currentDepartmentId,
            0,
            500,
            d => d.Name,
            true,
            cancellationToken) ?? new List<DepartmentEntity>();

        if (otherActiveDepts.Count == 0)
        {
            return Result.Success();
        }

        var allEmployees = employeeRepository is not null
            ? (await employeeRepository.GetAllAsync(includeInactive: true, cancellationToken: cancellationToken)) ?? Array.Empty<EmployeeResponseDto>()
            : Array.Empty<EmployeeResponseDto>();

        var employeesByUserId = allEmployees
            .Where(e => e.UserId != Guid.Empty)
            .GroupBy(e => e.UserId)
            .ToDictionary(g => g.Key, g => g.First());

        employeesByUserId.TryGetValue(candidateUserId, out var candidateInfo);
        var candidateDisplayName = candidateInfo?.FullName ?? "Nhân sự được chọn";

        foreach (var otherDept in otherActiveDepts)
        {
            var otherMembers = memberRepository is not null
                ? (await memberRepository.GetMembersByDepartmentIdAsync(otherDept.Id, cancellationToken)) ?? new List<DepartmentMemberEntity>()
                : new List<DepartmentMemberEntity>();

            var (otherMgrId, _, _) = ResolveEffectiveManagerFromLoaded(
                otherDept,
                otherMembers,
                allEmployees,
                employeesByUserId);

            if (otherMgrId.HasValue && otherMgrId.Value == candidateUserId)
            {
                return Result.Failure(new Error(
                    "Department.ManagerAlreadyAssignedElsewhere",
                    $"'{candidateDisplayName}' hiện đang là Quản lý của phòng ban '{otherDept.Name}'. Mỗi Quản lý chỉ được phụ trách tối đa 1 phòng ban.",
                    ErrorType.Validation));
            }
        }

        return Result.Success();
    }

    public static async Task<Result<Guid?>> SyncManagerAndHeadAsync(
        DepartmentEntity department,
        Guid? requestedManagerId,
        bool clearWhenNull,
        IDepartmentMemberRepository? memberRepository,
        IEmployeeProfileRepository? employeeRepository,
        IUserRepository? userRepository,
        CancellationToken cancellationToken,
        IDepartmentRepository? departmentRepository = null,
        IPositionRepository? positionRepository = null)
    {
        var previousManagerUserId = department.ManagerUserId;

        if (requestedManagerId.HasValue && requestedManagerId.Value != Guid.Empty)
        {
            var rawId = requestedManagerId.Value;
            Guid resolvedUserId = rawId;

            if (employeeRepository is not null)
            {
                var matchedProfile = await employeeRepository.GetByUserIdAsync(rawId, cancellationToken)
                    ?? await employeeRepository.GetByIdAsync(rawId, cancellationToken);

                if (matchedProfile is not null)
                {
                    if (!matchedProfile.IsActive)
                    {
                        return Result.Failure<Guid?>(new Error(
                            "Department.ManagerInactive",
                            "Nhân sự được chọn làm Trưởng phòng hiện đang ngưng hoạt động.",
                            ErrorType.Validation));
                    }

                    resolvedUserId = matchedProfile.UserId;
                }
                else if (userRepository is not null)
                {
                    var user = await userRepository.GetByIdAsync(rawId, cancellationToken);
                    if (user is null)
                    {
                        return Result.Failure<Guid?>(new Error(
                            "Department.ManagerNotFound",
                            "Không tìm thấy nhân sự được chọn làm Trưởng phòng.",
                            ErrorType.NotFound));
                    }

                    resolvedUserId = user.Id;
                }
            }

            var exclusiveCheck = await EnsureUserNotManagingAnotherDepartmentAsync(
                resolvedUserId,
                department.Id,
                departmentRepository,
                memberRepository,
                employeeRepository,
                cancellationToken);

            if (exclusiveCheck.IsFailure)
            {
                return Result.Failure<Guid?>(exclusiveCheck.Error);
            }

            department.SetManager(resolvedUserId);

            // 1. Đồng bộ ngay EmployeeProfile của Trưởng phòng mới -> thuộc phòng ban này & mang chức vụ MANAGER
            await SyncEmployeeProfileForDepartmentRoleAsync(
                resolvedUserId,
                department.Id,
                DepartmentMemberRole.Head,
                employeeRepository,
                positionRepository,
                memberRepository,
                cancellationToken);

            // 2. Thu thập các nhân sự từng là Head / Manager cũ của phòng ban này để hạ cả DepartmentMember lẫn Position về Thành viên
            var demotedUserIds = new HashSet<Guid>();
            if (previousManagerUserId.HasValue &&
                previousManagerUserId.Value != Guid.Empty &&
                previousManagerUserId.Value != resolvedUserId)
            {
                demotedUserIds.Add(previousManagerUserId.Value);
            }

            if (memberRepository is not null)
            {
                var existingMembers = await memberRepository.GetMembersByDepartmentIdAsync(
                    department.Id,
                    cancellationToken) ?? new List<DepartmentMemberEntity>();

                foreach (var oldHeadSnapshot in existingMembers.Where(m =>
                             m.IsActive &&
                             m.Role == DepartmentMemberRole.Head &&
                             m.UserId != resolvedUserId))
                {
                    demotedUserIds.Add(oldHeadSnapshot.UserId);
                    var trackedOldHead = await memberRepository.GetMemberAsync(
                        department.Id,
                        oldHeadSnapshot.UserId,
                        cancellationToken) ?? oldHeadSnapshot;

                    trackedOldHead.ChangeRole(DepartmentMemberRole.Member);
                    memberRepository.Update(trackedOldHead);
                }

                var targetMember = await memberRepository.GetMemberAsync(department.Id, resolvedUserId, cancellationToken)
                    ?? existingMembers.FirstOrDefault(m => m.UserId == resolvedUserId);

                if (targetMember is null)
                {
                    var created = DepartmentMemberEntity.Create(
                        department.Id,
                        resolvedUserId,
                        DepartmentMemberRole.Head);

                    if (created.IsSuccess && created.Value is not null)
                    {
                        await memberRepository.AddAsync(created.Value, cancellationToken);
                    }
                }
                else if (!targetMember.IsActive)
                {
                    targetMember.Restore(DepartmentMemberRole.Head);
                    memberRepository.Update(targetMember);
                }
                else if (targetMember.Role != DepartmentMemberRole.Head)
                {
                    targetMember.ChangeRole(DepartmentMemberRole.Head);
                    memberRepository.Update(targetMember);
                }
            }

            // Hạ cả những nhân viên trong phòng ban đang giữ Position = MANAGER cũ (nhưng không phải Trưởng phòng mới)
            if (employeeRepository is not null)
            {
                var allEmps = await employeeRepository.GetAllAsync(
                    departmentId: department.Id,
                    includeInactive: true,
                    cancellationToken: cancellationToken) ?? Array.Empty<EmployeeResponseDto>();

                foreach (var emp in allEmps.Where(e =>
                             e.UserId != Guid.Empty &&
                             e.UserId != resolvedUserId &&
                             IsManagerPosition(e.PositionCode, e.PositionName)))
                {
                    demotedUserIds.Add(emp.UserId);
                }
            }

            foreach (var demotedUserId in demotedUserIds)
            {
                await SyncEmployeeProfileForDepartmentRoleAsync(
                    demotedUserId,
                    department.Id,
                    DepartmentMemberRole.Member,
                    employeeRepository,
                    positionRepository,
                    memberRepository: null,
                    cancellationToken);
            }

            return Result.Success<Guid?>(resolvedUserId);
        }

        if (clearWhenNull)
        {
            var demotedUserIds = new HashSet<Guid>();
            if (previousManagerUserId.HasValue && previousManagerUserId.Value != Guid.Empty)
            {
                demotedUserIds.Add(previousManagerUserId.Value);
            }

            department.SetManager(null);

            if (memberRepository is not null)
            {
                var existingMembers = await memberRepository.GetMembersByDepartmentIdAsync(
                    department.Id,
                    cancellationToken) ?? new List<DepartmentMemberEntity>();

                foreach (var oldHeadSnapshot in existingMembers.Where(m => m.IsActive && m.Role == DepartmentMemberRole.Head))
                {
                    demotedUserIds.Add(oldHeadSnapshot.UserId);
                    var trackedOldHead = await memberRepository.GetMemberAsync(
                        department.Id,
                        oldHeadSnapshot.UserId,
                        cancellationToken) ?? oldHeadSnapshot;

                    trackedOldHead.ChangeRole(DepartmentMemberRole.Member);
                    memberRepository.Update(trackedOldHead);
                }
            }

            if (employeeRepository is not null)
            {
                var allEmps = await employeeRepository.GetAllAsync(
                    departmentId: department.Id,
                    includeInactive: true,
                    cancellationToken: cancellationToken) ?? Array.Empty<EmployeeResponseDto>();

                foreach (var emp in allEmps.Where(e =>
                             e.UserId != Guid.Empty &&
                             IsManagerPosition(e.PositionCode, e.PositionName)))
                {
                    demotedUserIds.Add(emp.UserId);
                }
            }

            foreach (var demotedUserId in demotedUserIds)
            {
                await SyncEmployeeProfileForDepartmentRoleAsync(
                    demotedUserId,
                    department.Id,
                    DepartmentMemberRole.Member,
                    employeeRepository,
                    positionRepository,
                    memberRepository: null,
                    cancellationToken);
            }
        }

        return Result.Success<Guid?>(department.ManagerUserId);
    }

    /// <summary>
    /// Xác định phạm vi quản lý nhân sự của người thao tác:
    /// - HasFullAccess = true: Admin/SuperAdmin hoặc người có Role được cấp quyền EMPLOYEE.CREATE / EMPLOYEE.UPDATE (HR).
    /// - ManagedDepartmentIds: danh sách phòng ban mà user là Trưởng phòng / Phó phòng (chỉ được duyệt & quản lý nhân sự trong phạm vi phòng mình).
    /// </summary>
    public static async Task<EmployeeManagementScope> ResolveEmployeeManagementScopeAsync(
        ICurrentUser? currentUser,
        IUserRepository? userRepository,
        IDepartmentRepository? departmentRepository,
        IDepartmentMemberRepository? departmentMemberRepository,
        IEmployeeProfileRepository? employeeRepository,
        CancellationToken cancellationToken,
        bool allowUpdatePermissionAsFullAccess = true)
    {
        if (currentUser is null || currentUser.IsAdmin)
        {
            return new EmployeeManagementScope(true, new HashSet<Guid>());
        }

        if (currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
        {
            return new EmployeeManagementScope(false, new HashSet<Guid>());
        }

        if (userRepository is not null)
        {
            var actorUser = await userRepository.GetByIdWithRolesAndPermissionsAsync(
                actorUserId,
                cancellationToken);

            if (actorUser is not null)
            {
                var explicitRolePermissions = actorUser.UserRoles
                    .Where(ur => ur.Role is not null)
                    .SelectMany(ur => ur.Role!.RolePermissions)
                    .Where(rp => rp.Permission is not null)
                    .Select(rp => rp.Permission!.Code.Value);

                var hasExplicitHrPermission = explicitRolePermissions.Any(code =>
                    string.Equals(code, PermissionConstants.Employee.Create, StringComparison.OrdinalIgnoreCase) ||
                    (allowUpdatePermissionAsFullAccess &&
                     string.Equals(code, PermissionConstants.Employee.Update, StringComparison.OrdinalIgnoreCase)));

                if (hasExplicitHrPermission)
                {
                    return new EmployeeManagementScope(true, new HashSet<Guid>());
                }
            }
        }

        var managedDepartmentIds = new HashSet<Guid>();
        if (departmentRepository is null)
        {
            return new EmployeeManagementScope(false, managedDepartmentIds);
        }

        var activeDepartments = await departmentRepository.GetPagedAsync(
            d => d.IsActive,
            0,
            500,
            d => d.Name,
            true,
            cancellationToken) ?? new List<DepartmentEntity>();

        if (activeDepartments.Count == 0)
        {
            return new EmployeeManagementScope(false, managedDepartmentIds);
        }

        var actorEmployees = employeeRepository is not null
            ? (await employeeRepository.GetAllAsync(includeInactive: false, cancellationToken: cancellationToken)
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

        foreach (var dept in activeDepartments)
        {
            if (dept.ManagerUserId.HasValue && candidateIds.Contains(dept.ManagerUserId.Value))
            {
                managedDepartmentIds.Add(dept.Id);
                continue;
            }

            if (departmentMemberRepository is not null)
            {
                var member = await departmentMemberRepository.GetMemberAsync(dept.Id, actorUserId, cancellationToken);
                if (member is { IsActive: true } &&
                    (member.Role == DepartmentMemberRole.Head || member.Role == DepartmentMemberRole.DeputyHead))
                {
                    managedDepartmentIds.Add(dept.Id);
                    continue;
                }
            }

            if (actorEmployees.Any(emp =>
                    emp.DepartmentId == dept.Id &&
                    (IsManagerPosition(emp.PositionCode, emp.PositionName) ||
                     IsDeputyManagerPosition(emp.PositionCode, emp.PositionName))))
            {
                managedDepartmentIds.Add(dept.Id);
            }
        }

        return new EmployeeManagementScope(false, managedDepartmentIds);
    }
}
