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
using Microsoft.IdentityModel.JsonWebTokens;

namespace EnterpriseTaskManagement.Infrastructure.Security;

public class PermissionChecker : IPermissionChecker
{
    private readonly IUserRepository _userRepository;
    private readonly ApplicationDbContext _context;

    public PermissionChecker(
        IUserRepository userRepository,
        ApplicationDbContext context)
    {
        _userRepository = userRepository;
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

        var perms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var userRole in dbUser.UserRoles)
        {
            foreach (var rolePermission in userRole.Role.RolePermissions)
            {
                perms.Add(rolePermission.Permission.Code.Value);
            }
        }

        if (perms.Contains(permission))
        {
            return true;
        }

        // Contextual: Nhân sự thuộc phòng ban HR (mã "HR") hoặc người có quyền tạo/sửa nhân viên đều được duyệt/cập nhật nhân viên và xem danh mục phòng ban/chức vụ
        var isHrDepartmentMember = await (
            from ep in _context.EmployeeProfiles.AsNoTracking()
            join dept in _context.Departments.AsNoTracking() on ep.DepartmentId equals dept.Id
            where ep.UserId == dbUser.Id &&
                  ep.IsActive &&
                  !ep.IsDeleted &&
                  dept.IsActive &&
                  !dept.IsDeleted &&
                  dept.Code.ToUpper() == "HR"
            select ep.Id)
            .AnyAsync();

        if (isHrDepartmentMember && (
            string.Equals(permission, "EMPLOYEE.VIEW", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "EMPLOYEE.VIEW_DETAIL", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "EMPLOYEE.CREATE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "EMPLOYEE.UPDATE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "POSITION.VIEW", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "DEPARTMENT.VIEW", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "DEPARTMENT.VIEW_DETAIL", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "DEPARTMENT_MEMBER.VIEW", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        // Contextual: Mọi nhân viên đang hoạt động (hoặc người có quyền tạo/sửa nhân viên) đều được xem danh mục phòng ban / nhân viên (Handler tự giới hạn phạm vi)
        if (string.Equals(permission, "EMPLOYEE.VIEW", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "EMPLOYEE.VIEW_DETAIL", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "DEPARTMENT.VIEW", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "DEPARTMENT.VIEW_DETAIL", StringComparison.OrdinalIgnoreCase))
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

        if (string.Equals(permission, "DEPARTMENT_MEMBER.CHANGE_ROLE", StringComparison.OrdinalIgnoreCase))
        {
            var isDeptHeadOnly = await _context.Departments
                .AsNoTracking()
                .AnyAsync(d => d.IsActive && !d.IsDeleted && d.ManagerUserId == dbUser.Id)
                || await _context.DepartmentMembers
                    .AsNoTracking()
                    .AnyAsync(dm => dm.UserId == dbUser.Id && dm.IsActive && dm.Role == DepartmentMemberRole.Head);

            if (isDeptHeadOnly)
            {
                return true;
            }
        }

        // Contextual: Nếu là quyền quản lý thành viên phòng ban hoặc duyệt/sửa nhân viên thuộc phòng ban mình phụ trách,
        // cho phép nếu user là Trưởng/Phó phòng của ít nhất 1 phòng ban (Handler sẽ kiểm tra phạm vi đúng phòng ban của mình).
        var isDeptLeaderQuery =
            string.Equals(permission, "DEPARTMENT.VIEW_DETAIL", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "DEPARTMENT_MEMBER.VIEW", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "DEPARTMENT_MEMBER.ADD", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "DEPARTMENT_MEMBER.REMOVE", StringComparison.OrdinalIgnoreCase) ||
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
            var isArchiveOrDelete =
                string.Equals(permission, "PROJECT.ARCHIVE", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(permission, "PROJECT.DELETE", StringComparison.OrdinalIgnoreCase);

            var isDeptHead = await _context.Departments
                .AsNoTracking()
                .AnyAsync(d => d.IsActive && !d.IsDeleted && d.ManagerUserId == dbUser.Id)
                || await _context.DepartmentMembers
                .AsNoTracking()
                .AnyAsync(dm => dm.IsActive && dm.UserId == dbUser.Id && dm.Role == DepartmentMemberRole.Head);

            var isDeptDeputy = !isDeptHead && await _context.DepartmentMembers
                .AsNoTracking()
                .AnyAsync(dm => dm.IsActive && dm.UserId == dbUser.Id && dm.Role == DepartmentMemberRole.DeputyHead);

            if (isArchiveOrDelete && isDeptDeputy)
            {
                return false;
            }

            var isProjectOrDeptManager = isDeptHead
                || (!isArchiveOrDelete && isDeptDeputy)
                || await _context.Projects
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(p => p.ManagerId == dbUser.Id ||
                    _context.EmployeeProfiles.Any(ep => ep.UserId == dbUser.Id && ep.Id == p.ManagerId))
                || await _context.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm => pm.IsActive &&
                    pm.Role == Domain.Enums.ProjectManagementEnum.ProjectMemberRole.ProjectManager &&
                    (pm.EmployeeId == dbUser.Id ||
                     _context.EmployeeProfiles.Any(ep => ep.UserId == dbUser.Id && ep.Id == pm.EmployeeId)));

            if (isProjectOrDeptManager)
            {
                return true;
            }
        }

        // Contextual: Báo cáo (/reports) — mở cho Trưởng phòng, Phó phòng và Quản lý dự án (PM) trong đúng phạm vi dữ liệu của mình.
        // Nhân viên thường và Viewer không được cấp quyền này để tránh lộ đánh giá hiệu suất đồng nghiệp.
        if (string.Equals(permission, "REPORT.VIEW", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "REPORT.EXPORT", StringComparison.OrdinalIgnoreCase))
        {
            var isReportManager =
                await _context.Departments
                    .AsNoTracking()
                    .AnyAsync(d => d.IsActive && !d.IsDeleted && d.ManagerUserId == dbUser.Id)
                || await _context.DepartmentMembers
                    .AsNoTracking()
                    .AnyAsync(dm =>
                        dm.IsActive &&
                        dm.UserId == dbUser.Id &&
                        (dm.Role == DepartmentMemberRole.Head || dm.Role == DepartmentMemberRole.DeputyHead))
                || await _context.Projects
                    .AsNoTracking()
                    .AnyAsync(p =>
                        !p.IsDeleted &&
                        (p.ManagerId == dbUser.Id ||
                         _context.EmployeeProfiles.Any(ep => ep.IsActive && !ep.IsDeleted && ep.UserId == dbUser.Id && ep.Id == p.ManagerId)))
                || await _context.ProjectMembers
                    .AsNoTracking()
                    .AnyAsync(pm =>
                        pm.IsActive &&
                        pm.Role == Domain.Enums.ProjectManagementEnum.ProjectMemberRole.ProjectManager &&
                        (pm.EmployeeId == dbUser.Id ||
                         _context.EmployeeProfiles.Any(ep => ep.IsActive && !ep.IsDeleted && ep.UserId == dbUser.Id && ep.Id == pm.EmployeeId)));

            if (isReportManager)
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
            result.Add("DEPARTMENT.VIEW");
            result.Add("DEPARTMENT.VIEW_DETAIL");
        }

        var rolePermissionCodes = await (
            from ur in _context.UserRoles.AsNoTracking()
            join rp in _context.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
            join perm in _context.Permissions.AsNoTracking() on rp.PermissionId equals perm.Id
            where ur.UserId == userId
            select perm.Code.Value)
            .ToListAsync(cancellationToken);

        var isHrDepartmentMember = profile is not null && profile.DepartmentId != Guid.Empty &&
            await _context.Departments
                .AsNoTracking()
                .AnyAsync(d =>
                    d.Id == profile.DepartmentId &&
                    d.IsActive &&
                    !d.IsDeleted &&
                    d.Code.ToUpper() == "HR",
                    cancellationToken);

        var hasExplicitHrPermission = isHrDepartmentMember || rolePermissionCodes.Any(code =>
            string.Equals(code, "EMPLOYEE.CREATE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "EMPLOYEE.UPDATE", StringComparison.OrdinalIgnoreCase));

        if (hasExplicitHrPermission)
        {
            result.Add("DEPARTMENT.VIEW");
            result.Add("DEPARTMENT.VIEW_DETAIL");
            result.Add("DEPARTMENT_MEMBER.VIEW");
            result.Add("EMPLOYEE.CREATE");
            result.Add("EMPLOYEE.UPDATE");
            result.Add("POSITION.VIEW");
        }

        var isDeptHeadOnly = await _context.Departments
                .AsNoTracking()
                .AnyAsync(d => d.IsActive && !d.IsDeleted && d.ManagerUserId == userId, cancellationToken)
            || await _context.DepartmentMembers
                .AsNoTracking()
                .AnyAsync(dm =>
                    dm.IsActive &&
                    dm.UserId == userId &&
                    dm.Role == DepartmentMemberRole.Head,
                    cancellationToken);

        var isDeptDeputyOnly = !isDeptHeadOnly && await _context.DepartmentMembers
            .AsNoTracking()
            .AnyAsync(dm =>
                dm.IsActive &&
                dm.UserId == userId &&
                dm.Role == DepartmentMemberRole.DeputyHead,
                cancellationToken);

        var isDeptHeadOrDeputy = isDeptHeadOnly || isDeptDeputyOnly;

        if (isDeptHeadOrDeputy)
        {
            result.Add("DEPARTMENT.VIEW");
            result.Add("DEPARTMENT.VIEW_DETAIL");
            result.Add("EMPLOYEE.CREATE");
            result.Add("EMPLOYEE.UPDATE");
            result.Add("POSITION.VIEW");
        }

        if (isDeptHeadOrDeputy)
        {
            result.Add("DEPARTMENT_MEMBER.VIEW");
            result.Add("DEPARTMENT_MEMBER.ADD");
            if (isDeptHeadOnly)
            {
                result.Add("DEPARTMENT_MEMBER.CHANGE_ROLE");
            }
            result.Add("DEPARTMENT_MEMBER.REMOVE");
        }

        var isProjectLeader = isDeptHeadOrDeputy;
        if (isProjectLeader)
        {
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

        if (isProjectLeader || isPmOfAnyProject)
        {
            result.Add("PROJECT.VIEW");
            result.Add("PROJECT.VIEW_DETAIL");
            result.Add("PROJECT.VIEW_STATISTIC");
            result.Add("PROJECT.UPDATE");
            result.Add("PROJECT.CLOSE");
            result.Add("PROJECT.REOPEN");
            if (!isDeptDeputyOnly)
            {
                result.Add("PROJECT.ARCHIVE");
                result.Add("PROJECT.DELETE");
            }
            result.Add("PROJECT.RESTORE");
            result.Add("PROJECT_MEMBER.VIEW");
            result.Add("PROJECT_MEMBER.ADD");
            result.Add("PROJECT_MEMBER.REMOVE");
            result.Add("TASK.DELETE");
        }

        var isActivePmOfAnyProject = await _context.Projects
                .AsNoTracking()
                .AnyAsync(p =>
                    !p.IsDeleted &&
                    (p.ManagerId == userId ||
                     (profile != null && p.ManagerId == profile.Id)),
                    cancellationToken)
            || await _context.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm =>
                    pm.IsActive &&
                    pm.Role == Domain.Enums.ProjectManagementEnum.ProjectMemberRole.ProjectManager &&
                    (pm.EmployeeId == userId || (profile != null && pm.EmployeeId == profile.Id)),
                    cancellationToken);

        if (isDeptHeadOrDeputy || isActivePmOfAnyProject)
        {
            result.Add("REPORT.VIEW");
            result.Add("REPORT.EXPORT");
        }

        return result;
    }
}
