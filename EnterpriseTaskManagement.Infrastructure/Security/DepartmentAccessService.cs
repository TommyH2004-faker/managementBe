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

        return await _db.Departments
            .AsNoTracking()
            .AnyAsync(
                department =>
                    department.Id == departmentId &&
                    department.IsActive &&
                    !department.IsDeleted &&
                    (department.ManagerUserId == userId.Value ||
                     _db.DepartmentMembers.Any(member =>
                         member.DepartmentId == department.Id &&
                         member.UserId == userId.Value &&
                         member.IsActive &&
                         (member.Role == DepartmentMemberRole.Head ||
                          member.Role == DepartmentMemberRole.DeputyHead))),
                cancellationToken);
    }

    public async Task<bool> CanManageDepartmentRolesAsync(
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

        return await _db.Departments
            .AsNoTracking()
            .AnyAsync(
                department =>
                    department.Id == departmentId &&
                    department.IsActive &&
                    !department.IsDeleted &&
                    (department.ManagerUserId == userId.Value ||
                     _db.DepartmentMembers.Any(member =>
                         member.DepartmentId == department.Id &&
                         member.UserId == userId.Value &&
                         member.IsActive &&
                         member.Role == DepartmentMemberRole.Head)),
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

        return await _db.Departments
            .AsNoTracking()
            .AnyAsync(
                department =>
                    department.Id == departmentId &&
                    department.IsActive &&
                    !department.IsDeleted &&
                    (department.ManagerUserId == userId.Value ||
                     _db.DepartmentMembers.Any(member =>
                         member.DepartmentId == department.Id &&
                         member.UserId == userId.Value &&
                         member.IsActive)),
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

        // Keep manager-only records and department memberships in the same scope.
        return query.Where(d =>
            d.ManagerUserId == userId.Value ||
            _db.DepartmentMembers.Any(member =>
                member.DepartmentId == d.Id &&
                member.UserId == userId.Value &&
                member.IsActive));
    }
}

