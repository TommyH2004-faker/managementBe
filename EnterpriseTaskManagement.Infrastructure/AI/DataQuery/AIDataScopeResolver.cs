using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery;

public sealed class AIDataScopeResolver : IAIDataScopeResolver
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public AIDataScopeResolver(
        ApplicationDbContext dbContext,
        ICurrentUser currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<AIDataScope> ResolveAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId;

        if (!userId.HasValue || userId.Value == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Không xác định được tài khoản hiện tại.");
        }

        var currentUserId = userId.Value;
        var isAdmin = _currentUser.IsAdmin;

        // 1. Tìm hồ sơ nhân viên bằng Users.Id.
        var employee = await _dbContext.EmployeeProfiles
            .AsNoTracking()
            .Where(x => x.UserId == currentUserId)
            .Select(x => new
            {
                x.Id,
                x.DepartmentId,
                x.IsActive
            })
            .FirstOrDefaultAsync(cancellationToken);

        // Chỉ sử dụng EmployeeId/DepartmentId khi hồ sơ đang hoạt động.
        var employeeId = employee?.IsActive == true
            ? employee.Id
            : (Guid?)null;

        var departmentId = employee?.IsActive == true
            ? employee.DepartmentId
            : (Guid?)null;

        // 2. Lấy các dự án mà tài khoản tham gia (với tư cách thành viên).
        // Hỗ trợ cả trường hợp ProjectMembers.EmployeeId lưu Users.Id hoặc EmployeeProfile.Id.
        var memberProjectIds = await _dbContext.ProjectMembers
            .AsNoTracking()
            .Where(x =>
                (x.EmployeeId == currentUserId || (employeeId.HasValue && x.EmployeeId == employeeId.Value)) &&
                x.IsActive)
            .Select(x => x.ProjectId)
            .Distinct()
            .ToListAsync(cancellationToken);

        // 3. Lấy các dự án mà tài khoản là Quản lý dự án (Project Manager).
        // Hỗ trợ cả ManagerId lưu Users.Id hoặc EmployeeProfile.Id.
        var managedProjectIds = await _dbContext.Projects
            .AsNoTracking()
            .Where(x =>
                x.ManagerId == currentUserId ||
                (employeeId.HasValue && x.ManagerId == employeeId.Value))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        // 4. Xác định phòng ban mà tài khoản quản lý (Trưởng phòng).
        var managedDepartmentIds = await _dbContext.Departments
            .AsNoTracking()
            .Where(x =>
                x.ManagerUserId == currentUserId ||
                (employeeId.HasValue && x.ManagerUserId == employeeId.Value))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var allowedProjectIds = memberProjectIds
            .Concat(managedProjectIds)
            .Distinct()
            .ToHashSet();

        // 5. Nếu là Trưởng phòng, bổ sung tất cả các dự án thuộc phòng ban quản lý
        if (managedDepartmentIds.Count > 0)
        {
            var deptProjectIds = await _dbContext.Projects
                .AsNoTracking()
                .Where(x => managedDepartmentIds.Contains(x.DepartmentId))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

            allowedProjectIds.UnionWith(deptProjectIds);
        }

        var allowedDepartmentIds = new HashSet<Guid>(managedDepartmentIds);

        if (departmentId.HasValue)
        {
            allowedDepartmentIds.Add(departmentId.Value);
        }

        var isProjectManager = managedProjectIds.Count > 0;
        var isDepartmentManager = managedDepartmentIds.Count > 0;

        // 6. Admin có quyền truy cập toàn bộ phạm vi.
        if (isAdmin)
        {
            return new AIDataScope
            {
                UserId = currentUserId,
                EmployeeId = employeeId,
                DepartmentId = departmentId,
                AllowedProjectIds = allowedProjectIds,
                AllowedDepartmentIds = allowedDepartmentIds,
                ManagedProjectIds = managedProjectIds,
                ManagedDepartmentIds = managedDepartmentIds,
                IsAdmin = true,
                IsProjectManager = isProjectManager,
                IsDepartmentManager = isDepartmentManager,
                CanAccessAllProjects = true,
                CanAccessAllDepartments = true
            };
        }

        return new AIDataScope
        {
            UserId = currentUserId,
            EmployeeId = employeeId,
            DepartmentId = departmentId,
            AllowedProjectIds = allowedProjectIds,
            AllowedDepartmentIds = allowedDepartmentIds,
            ManagedProjectIds = managedProjectIds,
            ManagedDepartmentIds = managedDepartmentIds,
            IsAdmin = false,
            IsProjectManager = isProjectManager,
            IsDepartmentManager = isDepartmentManager,
            CanAccessAllProjects = false,
            CanAccessAllDepartments = false
        };
    }
}
