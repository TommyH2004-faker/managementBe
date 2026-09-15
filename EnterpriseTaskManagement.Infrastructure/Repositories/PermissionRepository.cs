using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public class PermissionRepository : IPermissionRepository
{
    private readonly ApplicationDbContext _context;

    public PermissionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Permission?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await _context.Permissions
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Permission>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
            return Array.Empty<Permission>();

        return await _context.Permissions
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedList<Permission>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? search,
        string? sortBy,
        bool sortDescending,
        CancellationToken cancellationToken)
    {
        var query = _context.Permissions
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(x =>
                x.Code.Value.Contains(search) ||
                x.Module.Contains(search) ||
                x.Action.Contains(search) ||
                x.DisplayName.Contains(search));
        }

        query = sortBy?.Trim().ToLowerInvariant() switch
        {
            "code" => sortDescending
                ? query.OrderByDescending(x => x.Code.Value)
                : query.OrderBy(x => x.Code.Value),

            "module" => sortDescending
                ? query.OrderByDescending(x => x.Module)
                : query.OrderBy(x => x.Module),

            "action" => sortDescending
                ? query.OrderByDescending(x => x.Action)
                : query.OrderBy(x => x.Action),

            "displayname" => sortDescending
                ? query.OrderByDescending(x => x.DisplayName)
                : query.OrderBy(x => x.DisplayName),

            _ => query
                .OrderBy(x => x.Module)
                .ThenBy(x => x.Action)
        };

        var totalCount =
            await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return PagedList<Permission>.Create(
            items,
            pageNumber,
            pageSize,
            totalCount);
    }
        public async Task<IReadOnlyList<Permission>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return await _context.Permissions
            .AsNoTracking()
            .OrderBy(x => x.Module)
            .ThenBy(x => x.Action)
            .ToListAsync(cancellationToken);
    }
    public async Task<bool> IsCodeExist(
        string code,
        CancellationToken cancellationToken = default)
    {
        return await _context.Permissions
            .AnyAsync(
                x => x.Code.Value == code,
                cancellationToken);
    }

    public async Task AddAsync(
        Permission permission,
        CancellationToken cancellationToken = default)
    {
        await _context.Permissions.AddAsync(
            permission,
            cancellationToken);
    }

    public async Task DeleteAsync(Guid Id, CancellationToken cancellationToken = default)
    {
        var permission = await _context.Permissions.FindAsync(Id, cancellationToken);
        if (permission != null)
        {
            _context.Permissions.Remove(permission);
        }
    }

    public async Task<Permission> UpdateAsync(Permission permission, CancellationToken cancellationToken = default)
    {
        _context.Permissions.Update(permission);
        return permission;
    }
}
