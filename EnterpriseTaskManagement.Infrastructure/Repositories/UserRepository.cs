using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;
public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UserRepository> _logger;

    public UserRepository(
        ApplicationDbContext context,
        ILogger<UserRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("➕ Thêm user: {UserId}", user.Id);
        await _context.Users.AddAsync(user, cancellationToken);
    }

    public Task UpdateLastSeenAsync(
        Guid userId,
        DateTime seenAt,
        CancellationToken cancellationToken = default)
    {
        return _context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(u => u.LastSeenAt, seenAt),
                cancellationToken);
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Include(u => u.EmployeeProfile)
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        return await _context.Users
            .Include(u => u.EmployeeProfile)
            .Where(u => idList.Contains(u.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        return await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Email.Value == normalizedEmail, cancellationToken);
    }
    public async Task<User?> GetByUsernameWithRolesAndPermissionsAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        username = username.Trim().ToLowerInvariant();

        return await _context.Users
            .Include(u => u.EmployeeProfile)
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(
                u => u.Username.Value == username,
                cancellationToken);
    }
    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        var normalizedUsername = username.Trim().ToLowerInvariant();
        return await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Username.Value.ToLower() == normalizedUsername, cancellationToken);
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Cập nhật user: {UserId}", user.Id);

        var entry = _context.Entry(user);
        if (entry.State == EntityState.Detached)
        {
            _context.Users.Update(user);
        }
        else
        {
            _context.ChangeTracker.DetectChanges();
        }

        return Task.CompletedTask;
    }
    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var user = await GetByIdAsync(id, cancellationToken);

        if (user is null)
            return;

        _logger.LogInformation(
            "Deleting user: {UserId}",
            id);

        var deptMembers = await _context.DepartmentMembers
            .Where(dm => dm.UserId == id)
            .ToListAsync(cancellationToken);

        if (deptMembers.Count > 0)
        {
            _context.DepartmentMembers.RemoveRange(deptMembers);
        }

        _context.Users.Remove(user);
    }

    public async Task<User?> GetByIdWithRolesAndPermissionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Users
            .Include(u => u.EmployeeProfile)
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<PagedList<User>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? search,
        string? sortBy,
        bool sortDescending,
        CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
            pageNumber = 1;

        if (pageSize < 1)
            pageSize = 10;

        if (pageSize > 100)
            pageSize = 100;

        IQueryable<User> query = _context.Users
            .Include(user => user.UserRoles)
                .ThenInclude(userRole => userRole.Role)
            .AsNoTracking();

        // Search
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();

            query = query.Where(user =>
                user.Username.Value.Contains(keyword) ||
                user.Email.Value.Contains(keyword) ||
                user.FirstName.Contains(keyword) ||
                user.LastName.Contains(keyword));
        }

        // Sort
        query = sortBy?.Trim().ToLowerInvariant() switch
        {
            "username" => sortDescending
                ? query.OrderByDescending(user => user.Username.Value)
                : query.OrderBy(user => user.Username.Value),

            "email" => sortDescending
                ? query.OrderByDescending(user => user.Email.Value)
                : query.OrderBy(user => user.Email.Value),

            "fullname" => sortDescending
                ? query.OrderByDescending(user => user.FirstName)
                : query.OrderBy(user => user.FirstName),

            "status" => sortDescending
                ? query.OrderByDescending(user => user.Status)
                : query.OrderBy(user => user.Status),

            _ => query.OrderBy(user => user.Username.Value)
        };

        // Tổng số bản ghi
        var totalCount = await query.CountAsync(cancellationToken);

        // Lấy dữ liệu theo trang
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // PagedList của project bạn dùng Create()
        return PagedList<User>.Create(
            items,
            pageNumber,
            pageSize,
            totalCount);
    }
        public Task<bool> ExistsByUsernameAsync(
        string username,
        Guid? excludeUserId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedUsername = username.Trim().ToLowerInvariant();

        return _context.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                u => u.Username.Value.ToLower() == normalizedUsername
                    && (!excludeUserId.HasValue
                        || u.Id != excludeUserId.Value),
                cancellationToken);
    }

    public Task<bool> ExistsByEmailAsync(
        string email,
        Guid? excludeUserId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        return _context.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                u => u.Email.Value.ToLower() == normalizedEmail
                    && (!excludeUserId.HasValue
                        || u.Id != excludeUserId.Value),
                cancellationToken);
    }

        public Task<bool> HasVerifiedEmailAsync(
            Guid userId,
            string email,
            CancellationToken cancellationToken = default)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();

            return _context.EmailVerifications
                .AsNoTracking()
                .AnyAsync(
                    verification =>
                        verification.UserId == userId &&
                        verification.IsVerified &&
                        verification.Email.ToLower() == normalizedEmail,
                    cancellationToken);
        }

        public Task<int> CountActiveSuperAdminsAsync(
            Guid? excludeUserId = null,
            CancellationToken cancellationToken = default)
        {
            var query = _context.Users
                .AsNoTracking()
                .Where(user =>
                    !user.IsDeleted &&
                    user.Status == EnterpriseTaskManagement.Domain.Enums.IdentityEnum.UserStatus.Active &&
                    user.UserRoles.Any(userRole =>
                        userRole.Role.Code.Value == "SUPER_ADMIN"));

            if (excludeUserId.HasValue)
            {
                query = query.Where(user => user.Id != excludeUserId.Value);
            }

            return query.CountAsync(cancellationToken);
        }

        public Task<bool> ExistsByPhoneNumberAsync(
        string phoneNumber,
        Guid? excludeUserId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedPhoneNumber = phoneNumber.Trim();

        return _context.Users
            .AsNoTracking()
            .AnyAsync(
                u => u.PhoneNumber == normalizedPhoneNumber
                    && (!excludeUserId.HasValue
                        || u.Id != excludeUserId.Value),
                cancellationToken);
    }
}