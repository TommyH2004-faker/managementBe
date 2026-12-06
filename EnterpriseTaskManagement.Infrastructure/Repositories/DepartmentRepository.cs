using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Repositories
{
    public sealed class DepartmentRepository : IDepartmentRepository
    {
        private readonly ApplicationDbContext _context;

        public DepartmentRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<int> CountAsync(
            Expression<Func<Department, bool>> predicate,
            CancellationToken cancellationToken)
        {
            return await _context.Departments
                .AsNoTracking()
                .CountAsync(predicate, cancellationToken);
        }

        public async Task<List<Department>> GetPagedAsync(
            Expression<Func<Department, bool>> predicate,
            int skip,
            int take,
            Expression<Func<Department, object>> orderByKeySelector,
            bool ascending = true,
            CancellationToken cancellationToken = default)
        {
            IQueryable<Department> query = _context.Departments
                .AsNoTracking()
                .Where(predicate);

            query = ascending
                ? query.OrderBy(orderByKeySelector)
                : query.OrderByDescending(orderByKeySelector);

            return await query
                .Skip(skip)
                .Take(take)
                .ToListAsync(cancellationToken);
        }

        public async Task<bool> ExistsByCodeAsync(
            string code,
            Guid? excludeId,
            CancellationToken cancellationToken)
        {
            code = code.Trim();

            return await _context.Departments
                .AsNoTracking()
                .AnyAsync(
                    d =>
                        d.Code == code &&
                        (!excludeId.HasValue || d.Id != excludeId.Value),
                    cancellationToken);
        }

        public async Task<bool> ExistsByNameAsync(
            string name,
            Guid? excludeId,
            CancellationToken cancellationToken)
        {
            name = name.Trim();

            return await _context.Departments
                .AsNoTracking()
                .AnyAsync(
                    d =>
                        d.Name == name &&
                        (!excludeId.HasValue || d.Id != excludeId.Value),
                    cancellationToken);
        }

        public async Task<Department?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            return await _context.Departments
                .FirstOrDefaultAsync(
                    d => d.Id == id,
                    cancellationToken);
        }

        public async Task<Department?> GetByCodeAsync(
            string code,
            CancellationToken cancellationToken = default)
        {
            var normalizedCode = code.Trim().ToUpperInvariant();
            return await _context.Departments
                .FirstOrDefaultAsync(
                    d => d.Code == normalizedCode,
                    cancellationToken);
        }

        public async Task AddAsync(
            Department entity,
            CancellationToken cancellationToken)
        {
            await _context.Departments.AddAsync(
                entity,
                cancellationToken);
        }
        public async Task DeleteByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            var department = await _context.Departments
                .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

            if (department != null)
            {
                _context.Departments.Remove(department);
            }
        }
    }
}