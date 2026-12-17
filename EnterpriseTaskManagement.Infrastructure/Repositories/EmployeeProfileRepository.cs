using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class EmployeeProfileRepository : IEmployeeProfileRepository
{
    private readonly ApplicationDbContext _context;

    public EmployeeProfileRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        EmployeeProfile employee,
        CancellationToken cancellationToken = default)
    {
        await _context.EmployeeProfiles.AddAsync(employee, cancellationToken);
    }

    public Task DeleteAsync(
        EmployeeProfile employee,
        CancellationToken cancellationToken = default)
    {
        _context.EmployeeProfiles.Remove(employee);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<EmployeeResponseDto>> GetAllAsync(
        string? search = null,
        Guid? departmentId = null,
        Guid? positionId = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var normalizedSearch = search?.Trim().ToLower();

        var query =
            from employee in _context.EmployeeProfiles.AsNoTracking()
            join user in _context.Users.AsNoTracking()
                on employee.UserId equals user.Id
            join department in _context.Departments.AsNoTracking()
                on employee.DepartmentId equals department.Id
            join position in _context.Positions.AsNoTracking()
                on employee.PositionId equals position.Id
            where (includeInactive || employee.IsActive)
                && (!departmentId.HasValue || employee.DepartmentId == departmentId.Value)
                && (!positionId.HasValue || employee.PositionId == positionId.Value)
                && (string.IsNullOrWhiteSpace(normalizedSearch)
                    || employee.EmployeeCode.ToLower().Contains(normalizedSearch)
                    || employee.FullName.ToLower().Contains(normalizedSearch)
                    || employee.Email.ToLower().Contains(normalizedSearch))
            orderby employee.FullName
            select new EmployeeResponseDto
            {
                Id = employee.Id,
                UserId = employee.UserId,
                EmployeeCode = employee.EmployeeCode,
                FullName = employee.FullName,
                Email = employee.Email,
                Username = user.Username.Value,
                DepartmentId = employee.DepartmentId,
                DepartmentName = department.Name,
                PositionId = employee.PositionId,
                PositionCode = position.Code,
                PositionName = position.Name,
                JoinedDate = employee.JoinedDate,
                IsActive = employee.IsActive,
                CreatedDate = employee.CreatedAt
            };

        return await query.ToListAsync(cancellationToken);
    }

    public Task<EmployeeProfile?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.EmployeeProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<EmployeeProfile?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.EmployeeProfiles
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<EmployeeProfile?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.EmployeeProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
    }

    public Task<bool> ExistsByEmployeeCodeAsync(
        string employeeCode,
        CancellationToken cancellationToken = default)
    {
        return _context.EmployeeProfiles
            .AsNoTracking()
            .AnyAsync(x => x.EmployeeCode == employeeCode, cancellationToken);
    }

    public Task<bool> ExistsByEmployeeCodeAsync(
        string employeeCode,
        Guid excludeId,
        CancellationToken cancellationToken = default)
    {
        return _context.EmployeeProfiles
            .AsNoTracking()
            .AnyAsync(
                x => x.Id != excludeId && x.EmployeeCode == employeeCode,
                cancellationToken);
    }
   public Task<EmployeeProfile?> GetByUserIdWithDetailsAsync(
    Guid userId,
    CancellationToken cancellationToken = default)
{
    return _context.EmployeeProfiles
        .Include(e => e.Department)
        .Include(e => e.Position)
        .FirstOrDefaultAsync(
            e => e.UserId == userId,
            cancellationToken);
}

    public Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        return _context.EmployeeProfiles
            .AsNoTracking()
            .AnyAsync(
                e => e.Email.ToLower() == normalizedEmail,
                cancellationToken);
    }

    public Task<bool> ExistsByEmailAsync(
        string email,
        Guid excludeId,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        return _context.EmployeeProfiles
            .AsNoTracking()
            .AnyAsync(
                e => e.Id != excludeId
                    && e.Email.ToLower() == normalizedEmail,
                cancellationToken);
    }

    public async Task<IReadOnlyList<PendingAccountResponseDto>> GetPendingAccountsAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await _context.Users
            .AsNoTracking()
            .Where(u => !_context.EmployeeProfiles.Any(ep => ep.UserId == u.Id)
                     && !u.UserRoles.Any(ur =>
                         ur.Role.Code.Value == "ORG_ADMIN" ||
                         ur.Role.Code.Value == "SUPER_ADMIN"))
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new PendingAccountResponseDto(
                u.Id,
                u.Username.Value,
                u.Email.Value,
                (u.FirstName + " " + u.LastName).Trim(),
                u.IsEmailVerified,
                u.Status.ToString(),
                u.CreatedAt,
                u.RequestedDepartmentId,
                u.RequestedDepartmentId.HasValue
                    ? _context.Departments
                        .Where(d => d.Id == u.RequestedDepartmentId.Value)
                        .Select(d => d.Name)
                        .FirstOrDefault()
                    : null))
            .ToListAsync(cancellationToken);

        return items;
    }

    public async Task<string> GenerateNextEmployeeCodeAsync(
        CancellationToken cancellationToken = default)
    {
        var existingCodes = await _context.EmployeeProfiles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Select(e => e.EmployeeCode)
            .ToListAsync(cancellationToken);

        var maxNum = 0;
        var existingSet = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);

        foreach (var code in existingCodes)
        {
            if (string.IsNullOrWhiteSpace(code))
                continue;

            var trimmed = code.Trim().ToUpperInvariant();
            if (trimmed.StartsWith("EMP", StringComparison.Ordinal) &&
                int.TryParse(trimmed[3..], out var num) &&
                num > maxNum)
            {
                maxNum = num;
            }
        }

        var nextNum = maxNum + 1;
        string candidate;
        do
        {
            candidate = $"EMP{nextNum:D3}";
            nextNum++;
        } while (existingSet.Contains(candidate));

        return candidate;
    }
}