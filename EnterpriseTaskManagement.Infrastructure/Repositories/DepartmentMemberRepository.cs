using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class DepartmentMemberRepository : IDepartmentMemberRepository
{
    private readonly ApplicationDbContext _context;

    public DepartmentMemberRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DepartmentMember?> GetMemberAsync(
        Guid departmentId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DepartmentMembers
            .Include(dm => dm.User)
            .FirstOrDefaultAsync(
                dm => dm.DepartmentId == departmentId && dm.UserId == userId,
                cancellationToken);
    }

    public async Task<List<DepartmentMember>> GetMembersByDepartmentIdAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DepartmentMembers
            .AsNoTracking()
            .Include(dm => dm.User)
                .ThenInclude(u => u.EmployeeProfile)
                    .ThenInclude(ep => ep.Position)
            .Where(dm => dm.DepartmentId == departmentId && dm.IsActive)
            .OrderBy(dm => dm.Role)
            .ThenBy(dm => dm.JoinedDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsMemberAsync(
        Guid departmentId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DepartmentMembers
            .AsNoTracking()
            .AnyAsync(
                dm => dm.DepartmentId == departmentId && dm.UserId == userId && dm.IsActive,
                cancellationToken);
    }

    public async Task<bool> IsDepartmentHeadAsync(
        Guid departmentId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DepartmentMembers
            .AsNoTracking()
            .AnyAsync(
                dm => dm.DepartmentId == departmentId &&
                      dm.UserId == userId &&
                      dm.IsActive &&
                      (dm.Role == DepartmentMemberRole.Head || dm.Role == DepartmentMemberRole.DeputyHead),
                cancellationToken);
    }

    public async Task<int> CountActiveHeadsAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DepartmentMembers
            .AsNoTracking()
            .CountAsync(
                dm => dm.DepartmentId == departmentId &&
                      dm.IsActive &&
                      dm.Role == DepartmentMemberRole.Head,
                cancellationToken);
    }

    public async Task AddAsync(
        DepartmentMember member,
        CancellationToken cancellationToken = default)
    {
        await _context.DepartmentMembers.AddAsync(member, cancellationToken);
    }

    public void Update(DepartmentMember member)
    {
        _context.DepartmentMembers.Update(member);
    }

    public void Delete(DepartmentMember member)
    {
        _context.DepartmentMembers.Remove(member);
    }
}

