using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Security;

public sealed class DepartmentAccessService : IDepartmentAccessService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public DepartmentAccessService(
        ApplicationDbContext db,
        ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<bool> CanManageDepartmentAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        // 1. Quản trị viên hệ thống (Admin / Super Admin) có toàn quyền
        if (_currentUser.IsAdmin)
        {
            return true;
        }

        var userId = _currentUser.UserId;
        if (!userId.HasValue)
        {
            return false;
        }

        // 2. Kiểm tra xem người dùng có phải là Trưởng phòng hoặc Phó phòng của phòng ban này không
        return await _db.DepartmentMembers
            .AsNoTracking()
            .AnyAsync(
                dm => dm.DepartmentId == departmentId &&
                      dm.UserId == userId.Value &&
                      dm.IsActive &&
                      (dm.Role == DepartmentMemberRole.Head || dm.Role == DepartmentMemberRole.DeputyHead),
                cancellationToken);
    }

    public async Task<bool> CanViewDepartmentAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.IsAdmin)
        {
            return true;
        }

        var userId = _currentUser.UserId;
        if (!userId.HasValue)
        {
            return false;
        }

        // Là thành viên của phòng ban này
        return await _db.DepartmentMembers
            .AsNoTracking()
            .AnyAsync(
                dm => dm.DepartmentId == departmentId &&
                      dm.UserId == userId.Value &&
                      dm.IsActive,
                cancellationToken);
    }

    public IQueryable<Department> ApplyScope(IQueryable<Department> query)
    {
        if (_currentUser.IsAdmin)
        {
            return query;
        }

        var userId = _currentUser.UserId;
        if (!userId.HasValue)
        {
            return query.Where(_ => false);
        }

        // Nhân viên chỉ nhìn thấy các phòng ban mà mình là thành viên đang hoạt động
        return query.Where(d =>
            _db.DepartmentMembers.Any(dm =>
                dm.DepartmentId == d.Id &&
                dm.UserId == userId.Value &&
                dm.IsActive));
    }
}

