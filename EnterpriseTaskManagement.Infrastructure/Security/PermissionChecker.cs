using System;
using System.Linq;
using System.Security.Claims;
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

        // Contextual: Mọi nhân viên đang hoạt động đều được phép xem danh sách đồng nghiệp (Handler sẽ tự giới hạn phạm vi phòng ban của họ)
        if (string.Equals(permission, "EMPLOYEE.VIEW", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(permission, "EMPLOYEE.VIEW_DETAIL", StringComparison.OrdinalIgnoreCase))
        {
            var hasActiveProfile = await _context.EmployeeProfiles
                .AsNoTracking()
                .AnyAsync(ep => ep.UserId == dbUser.Id && ep.IsActive);

            if (hasActiveProfile)
            {
                return true;
            }
        }

        // Contextual: Nếu là quyền quản lý thành viên phòng ban, cho phép nếu user là Trưởng/Phó phòng của ít nhất 1 phòng ban
        if (permission.StartsWith("DEPARTMENT_MEMBER.", StringComparison.OrdinalIgnoreCase))
        {
            var isDeptHead = await _context.DepartmentMembers
                .AsNoTracking()
                .AnyAsync(dm => dm.UserId == dbUser.Id && dm.IsActive &&
                               (dm.Role == DepartmentMemberRole.Head || dm.Role == DepartmentMemberRole.DeputyHead));

            if (isDeptHead)
            {
                return true;
            }
        }

        // Contextual: Nếu là quyền quản trị dự án/thành viên dự án/xóa công việc, cho phép nếu user là Quản lý dự án (PM) hoặc Trưởng phòng ban chủ quản.
        // Handler sẽ tiếp tục kiểm tra chặt chẽ quyền sở hữu trên đúng ProjectId / DepartmentId cụ thể.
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
                .AsNoTracking()
                .AnyAsync(p => !p.IsDeleted && (p.ManagerId == dbUser.Id ||
                    _context.EmployeeProfiles.Any(ep => ep.UserId == dbUser.Id && ep.Id == p.ManagerId)))
                || await _context.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm => pm.IsActive &&
                    pm.Role == Domain.Enums.ProjectManagementEnum.ProjectMemberRole.ProjectManager &&
                    (pm.EmployeeId == dbUser.Id ||
                     _context.EmployeeProfiles.Any(ep => ep.UserId == dbUser.Id && ep.Id == pm.EmployeeId)))
                || await _context.Departments
                .AsNoTracking()
                .AnyAsync(d => d.IsActive && d.ManagerUserId == dbUser.Id)
                || await _context.DepartmentMembers
                .AsNoTracking()
                .AnyAsync(dm => dm.IsActive && dm.UserId == dbUser.Id && dm.Role == DepartmentMemberRole.Head);
            if (!isProjectOrDeptManager)
            {
                var empPositions = await (
                    from ep in _context.EmployeeProfiles.AsNoTracking()
                    join pos in _context.Positions.AsNoTracking() on ep.PositionId equals pos.Id
                    join dept in _context.Departments.AsNoTracking() on ep.DepartmentId equals dept.Id
                    where ep.IsActive && dept.IsActive && ep.UserId == dbUser.Id
                    select new { pos.Code, pos.Name })
                    .ToListAsync();

                isProjectOrDeptManager = empPositions.Any(x =>
                    EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(x.Code, x.Name));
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
}
