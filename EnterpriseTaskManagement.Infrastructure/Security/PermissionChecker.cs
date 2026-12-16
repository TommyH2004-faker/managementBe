using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.JsonWebTokens;

namespace EnterpriseTaskManagement.Infrastructure.Security;

public class PermissionChecker : IPermissionChecker
{
    private readonly IUserRepository _userRepository;
    private readonly IMemoryCache _cache;
    private readonly ApplicationDbContext _context;

    public PermissionChecker(
        IUserRepository userRepository,
        IMemoryCache cache,
        ApplicationDbContext context)
    {
        _userRepository = userRepository;
        _cache = cache;
        _context = context;
    }

    public async Task<bool> HasPermissionAsync(ClaimsPrincipal user, string permission)
    {
        if (user == null || !user.Identity?.IsAuthenticated == true)
            return false;

        // Try to resolve user by username claim first
        var username = user.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.UniqueName)?.Value
            ?? user.Identity?.Name;

        Domain.Entities.Identity.User? dbUser = null;

        if (!string.IsNullOrWhiteSpace(username))
        {
            dbUser = await _userRepository.GetByUsernameWithRolesAndPermissionsAsync(username.ToLowerInvariant());
        }

        if (dbUser is null)
        {
            var sub = user.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
            if (Guid.TryParse(sub, out var userId))
                dbUser = await _userRepository.GetByIdAsync(userId);
        }

        if (dbUser is null)
            return false;

        // SUPER_ADMIN có toàn quyền trên toàn hệ thống (Bypass)
        if (dbUser.UserRoles.Any(ur => ur.Role != null && string.Equals(ur.Role.Code.Value, "SUPER_ADMIN", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        var cacheKey = $"user_permissions_{dbUser.Id}";

        if (!_cache.TryGetValue<HashSet<string>>(cacheKey, out var perms))
        {
            perms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var ur in dbUser.UserRoles)
            {
                var role = ur.Role;
                foreach (var rp in role.RolePermissions)
                {
                    perms.Add(rp.Permission.Code.ToString());
                }
            }

            _cache.Set(cacheKey, perms, TimeSpan.FromMinutes(5));
        }

        if (perms.Contains(permission))
        {
            return true;
        }

        // Contextual: Mọi nhân viên đang hoạt động (hoặc người có quyền tạo/sửa nhân viên) đều được xem danh mục phòng ban / nhân viên (Handler tự giới hạn phạm vi)
        if (string.Equals(permission, "EMPLOYEE.VIEW", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "EMPLOYEE.VIEW_DETAIL", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "DEPARTMENT.VIEW", StringComparison.OrdinalIgnoreCase))
        {
            if (perms.Contains("EMPLOYEE.CREATE") || perms.Contains("EMPLOYEE.UPDATE"))
            {
                return true;
            }

            var hasActiveProfile = await _context.EmployeeProfiles
                .AsNoTracking()
                .AnyAsync(ep => ep.UserId == dbUser.Id && ep.IsActive);

            if (hasActiveProfile)
            {
                return true;
            }
        }

        // Contextual: Nếu là quyền quản lý thành viên phòng ban hoặc duyệt/sửa nhân viên thuộc phòng ban mình phụ trách,
        // cho phép nếu user là Trưởng/Phó phòng của ít nhất 1 phòng ban (Handler sẽ kiểm tra phạm vi đúng phòng ban của mình).
        var isDeptLeaderQuery =
            permission.StartsWith("DEPARTMENT_MEMBER.", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "EMPLOYEE.CREATE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "EMPLOYEE.UPDATE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "POSITION.VIEW", StringComparison.OrdinalIgnoreCase);

        if (isDeptLeaderQuery)
        {
            // Người có quyền tạo/sửa nhân viên (vd: Role HR tùy chỉnh) cần xem được danh sách chức vụ để gán vào hồ sơ
            if (string.Equals(permission, "POSITION.VIEW", StringComparison.OrdinalIgnoreCase) &&
                (perms.Contains("EMPLOYEE.CREATE") || perms.Contains("EMPLOYEE.UPDATE")))
            {
                return true;
            }

            var isDeptHead = await _context.Departments
                .AsNoTracking()
                .AnyAsync(d => d.IsActive && !d.IsDeleted && d.ManagerUserId == dbUser.Id)
                || await _context.DepartmentMembers
                    .AsNoTracking()
                    .AnyAsync(dm => dm.UserId == dbUser.Id && dm.IsActive &&
                                   (dm.Role == DepartmentMemberRole.Head || dm.Role == DepartmentMemberRole.DeputyHead));

            if (!isDeptHead)
            {
                var empPositions = await (
                    from ep in _context.EmployeeProfiles.AsNoTracking()
                    join pos in _context.Positions.AsNoTracking() on ep.PositionId equals pos.Id
                    join dept in _context.Departments.AsNoTracking() on ep.DepartmentId equals dept.Id
                    where ep.IsActive && !ep.IsDeleted && dept.IsActive && !dept.IsDeleted && ep.UserId == dbUser.Id
                    select new { pos.Code, pos.Name })
                    .ToListAsync();

                isDeptHead = empPositions.Any(x =>
                    EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(x.Code, x.Name) ||
                    EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsDeputyManagerPosition(x.Code, x.Name));
            }

            if (isDeptHead)
            {
                return true;
            }
        }

        // Contextual: Nếu là quyền quản trị dự án/thành viên dự án/xóa công việc, cho phép nếu user là Quản lý dự án (PM) hoặc Trưởng phòng ban chủ quản.
        // Dùng IgnoreQueryFilters cho Projects để PM vừa xóa mềm dự án vẫn vào được Thùng rác khôi phục dự án đó.
        if (string.Equals(permission, "PROJECT.CREATE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "PROJECT.UPDATE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "PROJECT.CLOSE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "PROJECT.REOPEN", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "PROJECT.ARCHIVE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "PROJECT.RESTORE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "PROJECT.DELETE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "PROJECT_MEMBER.ADD", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "PROJECT_MEMBER.REMOVE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "TASK.DELETE", StringComparison.OrdinalIgnoreCase))
        {
            var isProjectOrDeptManager = await _context.Projects
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(p => p.ManagerId == dbUser.Id ||
                    _context.EmployeeProfiles.Any(ep => ep.UserId == dbUser.Id && ep.Id == p.ManagerId))
                || await _context.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm => pm.IsActive &&
                    pm.Role == Domain.Enums.ProjectManagementEnum.ProjectMemberRole.ProjectManager &&
                    (pm.EmployeeId == dbUser.Id ||
                     _context.EmployeeProfiles.Any(ep => ep.UserId == dbUser.Id && ep.Id == pm.EmployeeId)))
                || await _context.Departments
                .AsNoTracking()
                .AnyAsync(d => d.IsActive && !d.IsDeleted && d.ManagerUserId == dbUser.Id)
                || await _context.DepartmentMembers
                .AsNoTracking()
                .AnyAsync(dm => dm.IsActive && dm.UserId == dbUser.Id &&
                               (dm.Role == DepartmentMemberRole.Head || dm.Role == DepartmentMemberRole.DeputyHead));
            if (!isProjectOrDeptManager)
            {
                var empPositions = await (
                    from ep in _context.EmployeeProfiles.AsNoTracking()
                    join pos in _context.Positions.AsNoTracking() on ep.PositionId equals pos.Id
                    join dept in _context.Departments.AsNoTracking() on ep.DepartmentId equals dept.Id
                    where ep.IsActive && !ep.IsDeleted && dept.IsActive && !dept.IsDeleted && ep.UserId == dbUser.Id
                    select new { pos.Code, pos.Name })
                    .ToListAsync();

                isProjectOrDeptManager = empPositions.Any(x =>
                    EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsEligibleProjectManagerPosition(x.Code, x.Name) ||
                    EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsDeputyManagerPosition(x.Code, x.Name));
            }

            if (isProjectOrDeptManager)
            {
                return true;
            }
        }

        // Contextual: Nếu là quyền xem dự án / kanban / task mà user tham gia dự án với tư cách thành viên, PM hoặc Trưởng phòng ban
        // (Tách riêng TASK.DELETE để Employee thường không bao giờ được cấp quyền xóa công việc)
        if (string.Equals(permission, "PROJECT.VIEW_DETAIL", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "PROJECT.VIEW_STATISTIC", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "PROJECT_MEMBER.VIEW", StringComparison.OrdinalIgnoreCase) ||
            (permission.StartsWith("TASK.", StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(permission, "TASK.DELETE", StringComparison.OrdinalIgnoreCase)))
        {
            var isProjectParticipant = await _context.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm => (pm.EmployeeId == dbUser.Id ||
                                _context.EmployeeProfiles.Any(ep => ep.UserId == dbUser.Id && ep.Id == pm.EmployeeId)) &&
                                pm.IsActive)
                || await _context.Projects
                .AsNoTracking()
                .AnyAsync(p => !p.IsDeleted && (p.ManagerId == dbUser.Id ||
                    _context.EmployeeProfiles.Any(ep => ep.UserId == dbUser.Id && ep.Id == p.ManagerId)))
                || await _context.Departments
                .AsNoTracking()
                .AnyAsync(d => d.IsActive && d.ManagerUserId == dbUser.Id)
                || await _context.DepartmentMembers
                .AsNoTracking()
                .AnyAsync(dm => dm.IsActive && dm.UserId == dbUser.Id && dm.Role == DepartmentMemberRole.Head);

            if (isProjectParticipant)
            {
                return true;
            }
        }

        return false;
    }

    public async Task<IReadOnlyCollection<string>> GetContextualPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            return Array.Empty<string>();

        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var profile = await _context.EmployeeProfiles
            .AsNoTracking()
            .Where(ep => ep.UserId == userId && ep.IsActive && !ep.IsDeleted)
            .Select(ep => new { ep.Id, ep.DepartmentId, ep.PositionId })
            .FirstOrDefaultAsync(cancellationToken);

        if (profile is not null)
        {
            result.Add("EMPLOYEE.VIEW");
            result.Add("EMPLOYEE.VIEW_DETAIL");
        }

        var rolePermissionCodes = await (
            from ur in _context.UserRoles.AsNoTracking()
            join rp in _context.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
            join perm in _context.Permissions.AsNoTracking() on rp.PermissionId equals perm.Id
            where ur.UserId == userId
            select perm.Code.Value)
            .ToListAsync(cancellationToken);

        var hasExplicitHrPermission = rolePermissionCodes.Any(code =>
            string.Equals(code, "EMPLOYEE.CREATE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "EMPLOYEE.UPDATE", StringComparison.OrdinalIgnoreCase));

        if (hasExplicitHrPermission)
        {
            result.Add("DEPARTMENT.VIEW");
            result.Add("POSITION.VIEW");
        }

        var isDeptHeadOrDeputy = await _context.Departments
                .AsNoTracking()
                .AnyAsync(d => d.IsActive && !d.IsDeleted && d.ManagerUserId == userId, cancellationToken)
            || await _context.DepartmentMembers
                .AsNoTracking()
                .AnyAsync(dm =>
                    dm.IsActive &&
                    dm.UserId == userId &&
                    (dm.Role == DepartmentMemberRole.Head || dm.Role == DepartmentMemberRole.DeputyHead),
                    cancellationToken);

        var isDeptLeader = isDeptHeadOrDeputy;

        if (!isDeptLeader && profile is not null && profile.PositionId != Guid.Empty)
        {
            var deptActive = await _context.Departments
                .AsNoTracking()
                .AnyAsync(d => d.Id == profile.DepartmentId && d.IsActive && !d.IsDeleted, cancellationToken);
            if (deptActive)
            {
                var pos = await _context.Positions
                    .AsNoTracking()
                    .Where(p => p.Id == profile.PositionId && p.IsActive)
                    .Select(p => new { p.Code, p.Name })
                    .FirstOrDefaultAsync(cancellationToken);

                if (pos is not null)
                {
                    if (EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(pos.Code, pos.Name) ||
                        EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsDeputyManagerPosition(pos.Code, pos.Name))
                    {
                        isDeptHeadOrDeputy = true;
                        isDeptLeader = true;
                    }
                    else if (EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsEligibleProjectManagerPosition(pos.Code, pos.Name))
                    {
                        isDeptLeader = true;
                    }
                }
            }
        }

        if (isDeptHeadOrDeputy)
        {
            result.Add("EMPLOYEE.CREATE");
            result.Add("EMPLOYEE.UPDATE");
            result.Add("POSITION.VIEW");
        }

        if (isDeptLeader)
        {
            result.Add("DEPARTMENT.VIEW");
            result.Add("DEPARTMENT_MEMBER.VIEW");
            result.Add("DEPARTMENT_MEMBER.ADD");
            result.Add("DEPARTMENT_MEMBER.CHANGE_ROLE");
            result.Add("DEPARTMENT_MEMBER.REMOVE");
            result.Add("PROJECT.CREATE");
        }

        var isPmOfAnyProject = await _context.Projects
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(p =>
                    p.ManagerId == userId ||
                    (profile != null && p.ManagerId == profile.Id),
                    cancellationToken)
            || await _context.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm =>
                    pm.IsActive &&
                    pm.Role == Domain.Enums.ProjectManagementEnum.ProjectMemberRole.ProjectManager &&
                    (pm.EmployeeId == userId || (profile != null && pm.EmployeeId == profile.Id)),
                    cancellationToken);

        if (isDeptLeader || isPmOfAnyProject)
        {
            result.Add("PROJECT.VIEW");
            result.Add("PROJECT.VIEW_DETAIL");
            result.Add("PROJECT.VIEW_STATISTIC");
            result.Add("PROJECT.UPDATE");
            result.Add("PROJECT.CLOSE");
            result.Add("PROJECT.REOPEN");
            result.Add("PROJECT.ARCHIVE");
            result.Add("PROJECT.RESTORE");
            result.Add("PROJECT.DELETE");
            result.Add("PROJECT_MEMBER.VIEW");
            result.Add("PROJECT_MEMBER.ADD");
            result.Add("PROJECT_MEMBER.REMOVE");
            result.Add("TASK.DELETE");
        }

        return result;
    }
}
