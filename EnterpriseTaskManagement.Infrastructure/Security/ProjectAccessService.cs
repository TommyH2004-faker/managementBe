using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Security;

public sealed class ProjectAccessService : IProjectAccessService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public ProjectAccessService(
        ApplicationDbContext db,
        ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public IQueryable<Project> ApplyScope(IQueryable<Project> query)
    {
        if (_currentUser.IsAdmin)
            return query;

        var userId = _currentUser.UserId;
        var employeeId = _currentUser.EmployeeId;

        if (!userId.HasValue)
            return query.Where(_ => false);

        return query.Where(project =>
            !project.IsDeleted &&
            (_db.EmployeeProfiles.Any(employee =>
                employee.IsActive &&
                employee.Id == project.ManagerId &&
                (employee.UserId == userId.Value ||
                 (employeeId.HasValue && employee.Id == employeeId.Value))) ||
             (employeeId.HasValue && project.ManagerId == employeeId.Value) ||
             project.ManagerId == userId.Value ||
             ((_db.Departments.Any(dept =>
                dept.Id == project.DepartmentId &&
                dept.IsActive &&
                dept.ManagerUserId.HasValue &&
                (dept.ManagerUserId.Value == userId.Value ||
                 (employeeId.HasValue && dept.ManagerUserId.Value == employeeId.Value))) ||
               _db.DepartmentMembers.Any(dm =>
                dm.DepartmentId == project.DepartmentId &&
                dm.IsActive &&
                dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head &&
                dm.UserId == userId.Value)) &&
              !_db.ProjectMembers.Any(removedMember =>
                removedMember.ProjectId == project.Id &&
                !removedMember.IsActive &&
                (removedMember.EmployeeId == userId.Value ||
                 (employeeId.HasValue && removedMember.EmployeeId == employeeId.Value) ||
                 _db.EmployeeProfiles.Any(ep =>
                    ep.Id == removedMember.EmployeeId &&
                    (ep.UserId == userId.Value ||
                     (employeeId.HasValue && ep.Id == employeeId.Value)))))) ||
             _db.ProjectMembers.Any(member =>
                member.ProjectId == project.Id &&
                member.IsActive &&
                (member.EmployeeId == userId.Value ||
                 (employeeId.HasValue && member.EmployeeId == employeeId.Value) ||
                 _db.EmployeeProfiles.Any(employee =>
                    employee.Id == member.EmployeeId &&
                    employee.IsActive &&
                    (employee.UserId == userId.Value ||
                     (employeeId.HasValue && employee.Id == employeeId.Value)))))));
            
    }

    public Task<bool> CanAccessAsync(
        Guid projectId,
        ProjectAction action,
        CancellationToken cancellationToken = default)
    {
        return ApplyScope(_db.Projects)
            .AsNoTracking()
            .AnyAsync(project => project.Id == projectId, cancellationToken);
    }

    public async Task<Result> EnsureMemberOrManagerAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty || userId == Guid.Empty)
        {
            return Result.Failure(new Error(
                "Project.NotMember",
                "Bạn không phải là thành viên hoặc Quản lý của dự án này nên không có quyền thực hiện thao tác.",
                ErrorType.Forbidden));
        }

        if (_currentUser.IsAdmin && _currentUser.UserId == userId)
            return Result.Success();

        var isParticipant = await IsMemberOrManagerAsync(projectId, userId, cancellationToken);
        if (!isParticipant)
        {
            return Result.Failure(new Error(
                "Project.NotMember",
                "Bạn không phải là thành viên hoặc Quản lý của dự án này nên không có quyền thực hiện thao tác.",
                ErrorType.Forbidden));
        }

        return Result.Success();
    }

    public async Task<(bool IsAssignee, bool HasActiveAssignees)?> GetTaskAssignmentStatusAsync(
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (taskId == Guid.Empty)
            return (false, false);

        var activeAssigneeIds = await _db.TaskAssignments
            .AsNoTracking()
            .Where(a => a.TaskId == taskId && a.IsActive)
            .Select(a => a.EmployeeId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (activeAssigneeIds.Count == 0)
            return (false, false);

        if (userId == Guid.Empty)
            return (false, true);

        var candidateIds = await ResolveCandidateIdsAsync(userId, cancellationToken);
        var isAssignee = activeAssigneeIds.Any(id => candidateIds.Contains(id));
        return (isAssignee, true);
    }

    public async Task<bool> IsDepartmentHeadAsync(
        Guid userId,
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || departmentId == Guid.Empty)
            return false;

        var candidateIds = await ResolveCandidateIdsAsync(userId, cancellationToken);

        var dept = await _db.Departments
            .AsNoTracking()
            .Where(d => d.Id == departmentId && d.IsActive && !d.IsDeleted)
            .Select(d => new { d.Id, d.ManagerUserId })
            .FirstOrDefaultAsync(cancellationToken);

        if (dept is null)
            return false;

        if (dept.ManagerUserId.HasValue && candidateIds.Contains(dept.ManagerUserId.Value))
            return true;

        var isDeptHead = await _db.DepartmentMembers
            .AsNoTracking()
            .AnyAsync(dm =>
                dm.DepartmentId == dept.Id &&
                dm.IsActive &&
                dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head &&
                candidateIds.Contains(dm.UserId),
                cancellationToken);

        if (isDeptHead)
            return true;

        // Fallback cho dữ liệu cũ chưa điền Department.ManagerUserId
        if (!dept.ManagerUserId.HasValue)
        {
            var employeeProfile = await _db.EmployeeProfiles
                .AsNoTracking()
                .Where(e => e.IsActive && !e.IsDeleted && e.DepartmentId == dept.Id &&
                            (e.UserId == userId || e.Id == userId))
                .Select(e => new { e.PositionId })
                .FirstOrDefaultAsync(cancellationToken);

            if (employeeProfile is not null && employeeProfile.PositionId != Guid.Empty)
            {
                var pos = await _db.Positions
                    .AsNoTracking()
                    .Where(p => p.Id == employeeProfile.PositionId && p.IsActive)
                    .Select(p => new { p.Code, p.Name })
                    .FirstOrDefaultAsync(cancellationToken);

                if (pos is not null &&
                    Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(pos.Code, pos.Name))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public async Task<bool> IsEligibleProjectManagerAsync(
        Guid userId,
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || departmentId == Guid.Empty)
            return false;

        var dept = await _db.Departments
            .AsNoTracking()
            .Where(d => d.Id == departmentId && d.IsActive && !d.IsDeleted)
            .Select(d => new { d.Id, d.ManagerUserId })
            .FirstOrDefaultAsync(cancellationToken);

        if (dept is null)
            return false;

        var employeeProfile = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && !e.IsDeleted && (e.UserId == userId || e.Id == userId))
            .Select(e => new { e.Id, e.UserId, e.DepartmentId, e.PositionId })
            .FirstOrDefaultAsync(cancellationToken);

        var resolvedUserId = employeeProfile?.UserId is Guid epUid && epUid != Guid.Empty
            ? epUid
            : userId;

        // 1. Tài khoản phải đang active và có userId hợp lệ
        var userIsActive = await _db.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.Id == resolvedUserId &&
                !u.IsDeleted &&
                u.Status == Domain.Enums.IdentityEnum.UserStatus.Active,
                cancellationToken);

        if (!userIsActive)
            return false;

        var candidateIds = new HashSet<Guid> { userId, resolvedUserId };
        if (employeeProfile is not null)
            candidateIds.Add(employeeProfile.Id);

        // 2. Là Trưởng phòng của chính departmentId (ManagerUserId hoặc DepartmentMemberRole.Head)
        if (dept.ManagerUserId.HasValue && candidateIds.Contains(dept.ManagerUserId.Value))
            return true;

        var isHeadMember = await _db.DepartmentMembers
            .AsNoTracking()
            .AnyAsync(dm =>
                dm.DepartmentId == dept.Id &&
                dm.IsActive &&
                dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head &&
                candidateIds.Contains(dm.UserId),
                cancellationToken);

        if (isHeadMember)
            return true;

        // 3. Thuộc phòng ban departmentId (active) và là nhân sự chính thức (loại trừ Thực tập sinh)
        var belongsToDepartment =
            (employeeProfile is not null && employeeProfile.DepartmentId == dept.Id) ||
            await _db.DepartmentMembers
                .AsNoTracking()
                .AnyAsync(dm =>
                    dm.DepartmentId == dept.Id &&
                    dm.IsActive &&
                    candidateIds.Contains(dm.UserId),
                    cancellationToken);

        if (!belongsToDepartment)
            return false;

        if (employeeProfile is not null && employeeProfile.PositionId != Guid.Empty)
        {
            var pos = await _db.Positions
                .AsNoTracking()
                .Where(p => p.Id == employeeProfile.PositionId && p.IsActive)
                .Select(p => new { p.Code, p.Name })
                .FirstOrDefaultAsync(cancellationToken);

            if (pos is not null)
            {
                var combinedLower = $"{pos.Code} {pos.Name}".ToLowerInvariant();
                if (combinedLower.Contains("intern") || combinedLower.Contains("thực tập"))
                {
                    return false;
                }
            }
        }

        return true;
    }

    public async Task<bool?> IsEligibleProjectManagerForProjectAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty || userId == Guid.Empty)
            return false;

        var projectInfo = await _db.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId && !p.IsDeleted)
            .Select(p => new { p.Id, p.DepartmentId })
            .FirstOrDefaultAsync(cancellationToken);

        if (projectInfo is null)
            return false;

        // 1. Đủ điều kiện theo phòng ban chủ quản (nhân sự chính thức hoặc Trưởng phòng)
        if (projectInfo.DepartmentId != Guid.Empty &&
            await IsEligibleProjectManagerAsync(userId, projectInfo.DepartmentId, cancellationToken))
        {
            return true;
        }

        // 2. Hoặc đang là thành viên chính thức (active, không phải Viewer, không phải Thực tập sinh) của chính dự án này
        var employeeProfile = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && !e.IsDeleted && (e.UserId == userId || e.Id == userId))
            .Select(e => new { e.Id, e.UserId, e.PositionId })
            .FirstOrDefaultAsync(cancellationToken);

        if (employeeProfile is null)
            return false;

        var resolvedUserId = employeeProfile.UserId != Guid.Empty ? employeeProfile.UserId : userId;

        var userIsActive = await _db.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.Id == resolvedUserId &&
                !u.IsDeleted &&
                u.Status == Domain.Enums.IdentityEnum.UserStatus.Active,
                cancellationToken);

        if (!userIsActive)
            return false;

        if (employeeProfile.PositionId != Guid.Empty)
        {
            var pos = await _db.Positions
                .AsNoTracking()
                .Where(p => p.Id == employeeProfile.PositionId && p.IsActive)
                .Select(p => new { p.Code, p.Name })
                .FirstOrDefaultAsync(cancellationToken);

            if (pos is not null)
            {
                var combinedLower = $"{pos.Code} {pos.Name}".ToLowerInvariant();
                if (combinedLower.Contains("intern") || combinedLower.Contains("thực tập"))
                    return false;
            }
        }

        var candidateIds = new HashSet<Guid> { userId, resolvedUserId, employeeProfile.Id };
        return await _db.ProjectMembers
            .AsNoTracking()
            .AnyAsync(pm =>
                pm.ProjectId == projectId &&
                pm.IsActive &&
                pm.Role != Domain.Enums.ProjectManagementEnum.ProjectMemberRole.Viewer &&
                candidateIds.Contains(pm.EmployeeId),
                cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectManagerCandidateDto>> GetEligibleProjectManagerCandidatesAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty)
            return Array.Empty<ProjectManagerCandidateDto>();

        var projectInfo = await _db.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId && !p.IsDeleted)
            .Select(p => new { p.Id, p.DepartmentId, p.ManagerId })
            .FirstOrDefaultAsync(cancellationToken);

        if (projectInfo is null)
            return Array.Empty<ProjectManagerCandidateDto>();

        // 1. Thành viên dự án đang hoạt động và không phải Viewer
        var projectMembers = await _db.ProjectMembers
            .AsNoTracking()
            .Where(pm =>
                pm.ProjectId == projectId &&
                pm.IsActive &&
                pm.Role != Domain.Enums.ProjectManagementEnum.ProjectMemberRole.Viewer)
            .Select(pm => new { pm.EmployeeId, pm.Role })
            .ToListAsync(cancellationToken);

        var projectMemberRoleMap = new Dictionary<Guid, string>();
        foreach (var pm in projectMembers)
        {
            projectMemberRoleMap[pm.EmployeeId] = pm.Role.ToString();
        }

        // 2. Nhân sự thuộc phòng ban chủ quản (ManagerUserId, DepartmentMembers active, EmployeeProfiles.DepartmentId)
        var deptHeadIds = new HashSet<Guid>();
        var deptMemberIds = new HashSet<Guid>();

        if (projectInfo.DepartmentId != Guid.Empty)
        {
            var dept = await _db.Departments
                .AsNoTracking()
                .Where(d => d.Id == projectInfo.DepartmentId && d.IsActive && !d.IsDeleted)
                .Select(d => new { d.Id, d.ManagerUserId })
                .FirstOrDefaultAsync(cancellationToken);

            if (dept is not null)
            {
                if (dept.ManagerUserId.HasValue && dept.ManagerUserId.Value != Guid.Empty)
                {
                    deptHeadIds.Add(dept.ManagerUserId.Value);
                    deptMemberIds.Add(dept.ManagerUserId.Value);
                }

                var dmRows = await _db.DepartmentMembers
                    .AsNoTracking()
                    .Where(dm => dm.DepartmentId == dept.Id && dm.IsActive)
                    .Select(dm => new { dm.UserId, dm.Role })
                    .ToListAsync(cancellationToken);

                foreach (var dm in dmRows)
                {
                    if (dm.UserId == Guid.Empty) continue;
                    deptMemberIds.Add(dm.UserId);
                    if (dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head)
                    {
                        deptHeadIds.Add(dm.UserId);
                    }
                }
            }
        }

        var allLookupIds = new HashSet<Guid>(projectMemberRoleMap.Keys);
        allLookupIds.UnionWith(deptMemberIds);

        var candidateProfiles = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e =>
                e.IsActive &&
                !e.IsDeleted &&
                e.UserId != Guid.Empty &&
                (
                    (projectInfo.DepartmentId != Guid.Empty && e.DepartmentId == projectInfo.DepartmentId) ||
                    allLookupIds.Contains(e.UserId) ||
                    allLookupIds.Contains(e.Id)
                ))
            .Select(e => new
            {
                e.Id,
                e.UserId,
                e.FullName,
                e.Email,
                e.DepartmentId,
                e.PositionId,
            })
            .ToListAsync(cancellationToken);

        if (candidateProfiles.Count == 0)
            return Array.Empty<ProjectManagerCandidateDto>();

        var userIds = candidateProfiles.Select(e => e.UserId).Distinct().ToList();
        var activeUserIds = await _db.Users
            .AsNoTracking()
            .Where(u =>
                userIds.Contains(u.Id) &&
                !u.IsDeleted &&
                u.Status == Domain.Enums.IdentityEnum.UserStatus.Active)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
        var activeUserIdSet = activeUserIds.ToHashSet();

        var positionIds = candidateProfiles
            .Where(e => e.PositionId != Guid.Empty)
            .Select(e => e.PositionId)
            .Distinct()
            .ToList();
        var positionMap = positionIds.Count > 0
            ? await _db.Positions
                .AsNoTracking()
                .Where(p => positionIds.Contains(p.Id) && p.IsActive)
                .Select(p => new { p.Id, p.Code, p.Name })
                .ToDictionaryAsync(p => p.Id, cancellationToken)
            : new();

        var departmentIds = candidateProfiles
            .Where(e => e.DepartmentId != Guid.Empty)
            .Select(e => e.DepartmentId)
            .Distinct()
            .ToList();
        var departmentMap = departmentIds.Count > 0
            ? await _db.Departments
                .AsNoTracking()
                .Where(d => departmentIds.Contains(d.Id))
                .Select(d => new { d.Id, d.Name })
                .ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken)
            : new Dictionary<Guid, string>();

        var results = new List<ProjectManagerCandidateDto>();
        var seenUserIds = new HashSet<Guid>();

        foreach (var emp in candidateProfiles)
        {
            if (!activeUserIdSet.Contains(emp.UserId))
                continue;
            if (!seenUserIds.Add(emp.UserId))
                continue;

            // Loại bỏ PM hiện tại
            if (projectInfo.ManagerId != Guid.Empty &&
                (emp.UserId == projectInfo.ManagerId || emp.Id == projectInfo.ManagerId))
            {
                continue;
            }

            var isHead = deptHeadIds.Contains(emp.UserId) || deptHeadIds.Contains(emp.Id);
            string? positionName = null;
            if (emp.PositionId != Guid.Empty && positionMap.TryGetValue(emp.PositionId, out var pos))
            {
                positionName = pos.Name;
                var combinedLower = $"{pos.Code} {pos.Name}".ToLowerInvariant();
                if (!isHead && (combinedLower.Contains("intern") || combinedLower.Contains("thực tập")))
                {
                    continue;
                }
            }

            string? projectRole = null;
            var isProjectMember =
                projectMemberRoleMap.TryGetValue(emp.UserId, out projectRole) ||
                projectMemberRoleMap.TryGetValue(emp.Id, out projectRole);

            departmentMap.TryGetValue(emp.DepartmentId, out var departmentName);

            results.Add(new ProjectManagerCandidateDto(
                emp.UserId,
                emp.Id,
                emp.FullName,
                emp.Email,
                departmentName,
                positionName,
                isProjectMember,
                projectRole,
                isHead));
        }

        return results
            .OrderByDescending(c => c.IsProjectMember)
            .ThenByDescending(c => c.IsDepartmentHead)
            .ThenBy(c => c.FullName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public async Task<bool?> CanCreateProjectInDepartmentAsync(
        Guid userId,
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || departmentId == Guid.Empty)
            return false;

        var dept = await _db.Departments
            .AsNoTracking()
            .Where(d => d.Id == departmentId && d.IsActive && !d.IsDeleted)
            .Select(d => new { d.Id, d.ManagerUserId })
            .FirstOrDefaultAsync(cancellationToken);

        if (dept is null)
            return false;

        var employeeProfile = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && !e.IsDeleted && (e.UserId == userId || e.Id == userId))
            .Select(e => new { e.Id, e.UserId, e.DepartmentId, e.PositionId })
            .FirstOrDefaultAsync(cancellationToken);

        var resolvedUserId = employeeProfile?.UserId is Guid epUid && epUid != Guid.Empty
            ? epUid
            : userId;

        var candidateIds = new HashSet<Guid> { userId, resolvedUserId };
        if (employeeProfile is not null)
            candidateIds.Add(employeeProfile.Id);

        if (dept.ManagerUserId.HasValue && candidateIds.Contains(dept.ManagerUserId.Value))
            return true;

        var isHeadOrDeputy = await _db.DepartmentMembers
            .AsNoTracking()
            .AnyAsync(dm =>
                dm.DepartmentId == dept.Id &&
                dm.IsActive &&
                (dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head ||
                 dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.DeputyHead) &&
                candidateIds.Contains(dm.UserId),
                cancellationToken);

        if (isHeadOrDeputy)
            return true;

        // Chỉ Trưởng phòng / Phó phòng (Department.ManagerUserId hoặc DepartmentMembers Head/DeputyHead) mới có quyền tạo dự án trong phòng ban;
        // không suy quyền từ tên/mã Position.
        return false;
    }

    public async Task<bool> IsProjectManagerValidAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty)
            return false;

        var projectInfo = await _db.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId && !p.IsDeleted)
            .Select(p => new { p.ManagerId, p.DepartmentId })
            .FirstOrDefaultAsync(cancellationToken);

        if (projectInfo is null || projectInfo.ManagerId == Guid.Empty)
            return false;

        return await IsEligibleProjectManagerForProjectAsync(projectId, projectInfo.ManagerId, cancellationToken) ?? false;
    }

    private async Task<HashSet<Guid>> ResolveCandidateIdsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var candidateIds = new HashSet<Guid> { userId };
        var employeeProfile = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && !e.IsDeleted && (e.UserId == userId || e.Id == userId))
            .Select(e => new { e.Id, e.UserId })
            .FirstOrDefaultAsync(cancellationToken);

        if (employeeProfile is not null)
        {
            candidateIds.Add(employeeProfile.Id);
            if (employeeProfile.UserId != Guid.Empty)
                candidateIds.Add(employeeProfile.UserId);
        }

        return candidateIds;
    }

    public async Task<bool> IsProjectManagerAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty || userId == Guid.Empty)
            return false;

        var projectInfo = await _db.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId && !p.IsDeleted)
            .Select(p => new { p.ManagerId, p.DepartmentId })
            .FirstOrDefaultAsync(cancellationToken);

        if (projectInfo is null)
            return false;

        var candidateIds = await ResolveCandidateIdsAsync(userId, cancellationToken);

        // 1. Trưởng phòng chủ quản hiện tại của project.DepartmentId (chưa bị gỡ khỏi dự án) luôn có quyền quản lý dự án của phòng mình (Mục 2.1)
        if (projectInfo.DepartmentId != Guid.Empty)
        {
            var wasExplicitlyRemoved = await _db.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm =>
                    pm.ProjectId == projectId &&
                    !pm.IsActive &&
                    candidateIds.Contains(pm.EmployeeId),
                    cancellationToken);

            if (!wasExplicitlyRemoved &&
                await IsDepartmentHeadAsync(userId, projectInfo.DepartmentId, cancellationToken))
            {
                return true;
            }
        }

        // 2. PM dự án (R2, R3, R5): phải là project.ManagerId, đang là thành viên active với role ProjectManager,
        //    VÀ vẫn thỏa IsEligibleProjectManagerAsync(userId, project.DepartmentId) tại thời điểm thao tác
        if (projectInfo.ManagerId != Guid.Empty && candidateIds.Contains(projectInfo.ManagerId))
        {
            var isActivePmMember = await _db.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm =>
                    pm.ProjectId == projectId &&
                    pm.IsActive &&
                    pm.Role == Domain.Enums.ProjectManagementEnum.ProjectMemberRole.ProjectManager &&
                    candidateIds.Contains(pm.EmployeeId),
                    cancellationToken);

            if (isActivePmMember &&
                (await IsEligibleProjectManagerForProjectAsync(projectId, userId, cancellationToken) ?? false))
            {
                return true;
            }
        }

        return false;
    }

    public async Task<bool> IsDepartmentDeputyHeadForProjectAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty || userId == Guid.Empty)
            return false;

        var projectDeptId = await _db.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId && !p.IsDeleted)
            .Select(p => p.DepartmentId)
            .FirstOrDefaultAsync(cancellationToken);

        if (projectDeptId == Guid.Empty)
            return false;

        if (await IsDepartmentHeadAsync(userId, projectDeptId, cancellationToken))
            return false;

        var candidateIds = await ResolveCandidateIdsAsync(userId, cancellationToken);
        return await _db.DepartmentMembers
            .AsNoTracking()
            .AnyAsync(dm =>
                dm.DepartmentId == projectDeptId &&
                dm.IsActive &&
                dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.DeputyHead &&
                candidateIds.Contains(dm.UserId),
                cancellationToken);
    }

    public async Task<bool> IsMemberOrManagerAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty || userId == Guid.Empty)
            return false;

        if (await IsProjectManagerAsync(projectId, userId, cancellationToken))
            return true;

        var employeeProfileId = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && (e.UserId == userId || e.Id == userId))
            .Select(e => new { e.Id, e.UserId })
            .FirstOrDefaultAsync(cancellationToken);

        var candidateIds = new HashSet<Guid> { userId };
        if (employeeProfileId is not null)
        {
            candidateIds.Add(employeeProfileId.Id);
            if (employeeProfileId.UserId != Guid.Empty)
                candidateIds.Add(employeeProfileId.UserId);
        }

        return await _db.ProjectMembers
            .AsNoTracking()
            .AnyAsync(pm =>
                pm.ProjectId == projectId &&
                pm.IsActive &&
                candidateIds.Contains(pm.EmployeeId),
                cancellationToken);
    }

    public async Task<bool> IsViewerOnlyAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty || userId == Guid.Empty)
            return false;

        if (await IsProjectManagerAsync(projectId, userId, cancellationToken))
            return false;

        var candidateIds = await ResolveCandidateIdsAsync(userId, cancellationToken);
        var activeRoles = await _db.ProjectMembers
            .AsNoTracking()
            .Where(pm =>
                pm.ProjectId == projectId &&
                pm.IsActive &&
                candidateIds.Contains(pm.EmployeeId))
            .Select(pm => pm.Role)
            .ToListAsync(cancellationToken);

        return activeRoles.Count > 0 &&
               activeRoles.All(r => r == Domain.Enums.ProjectManagementEnum.ProjectMemberRole.Viewer);
    }

    public async Task<Guid?> GetTaskProjectIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .AsNoTracking()
            .Where(task => task.Id == taskId)
            .Select(task => (Guid?)task.ProjectId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetAttachmentProjectIdAsync(
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from att in _db.TaskAttachments.AsNoTracking()
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on att.TaskId equals task.Id
            where att.Id == attachmentId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetChecklistProjectIdAsync(
        Guid checklistId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from cl in _db.Checklists.AsNoTracking()
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on cl.TaskId equals task.Id
            where cl.Id == checklistId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetChecklistItemProjectIdAsync(
        Guid checklistItemId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from item in _db.ChecklistItems.AsNoTracking()
            join cl in _db.Checklists.AsNoTracking() on item.ChecklistId equals cl.Id
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on cl.TaskId equals task.Id
            where item.Id == checklistItemId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetCommentProjectIdAsync(
        Guid commentId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from cm in _db.TaskComments.AsNoTracking()
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on cm.TaskId equals task.Id
            where cm.Id == commentId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetLabelProjectIdAsync(
        Guid labelId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Labels
            .AsNoTracking()
            .Where(l => l.Id == labelId)
            .Select(l => (Guid?)l.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetDependencyProjectIdAsync(
        Guid dependencyId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from dep in _db.TaskDependencies.AsNoTracking()
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on dep.SuccessorTaskId equals task.Id
            where dep.Id == dependencyId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetWorkLogProjectIdAsync(
        Guid workLogId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from wl in _db.WorkLogs.AsNoTracking()
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on wl.TaskId equals task.Id
            where wl.Id == workLogId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> CanWriteAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return ApplyScope(_db.Projects)
            .AsNoTracking()
            .AnyAsync(project =>
                project.Id == projectId &&
                (project.Status ==
                    Domain.Enums.ProjectManagementEnum.ProjectStatus.Planning ||
                 project.Status ==
                    Domain.Enums.ProjectManagementEnum.ProjectStatus.Active),
                cancellationToken);
    }
}
