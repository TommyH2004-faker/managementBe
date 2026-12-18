using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;
 
public class PositionRepository : IPositionRepository
    {
        private readonly ApplicationDbContext _dbContext;
 
        public PositionRepository(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }
 
        /// <summary>
        /// Lấy tất cả chức vụ (có hoặc không bao gồm chức vụ không hoạt động)
        /// </summary>
        public async Task<IEnumerable<Position>> GetAllAsync(
            bool includeInactive = false,
            CancellationToken cancellationToken = default)
        {
            var query = _dbContext.Positions
                .Include(p => p.Department)
                .AsQueryable();
 
            if (!includeInactive)
                query = query.Where(p => p.IsActive);
 
            return await query
                .OrderBy(p => p.Name)
                .ToListAsync(cancellationToken);
        }
 
        /// <summary>
        /// Lấy chức vụ theo ID
        /// </summary>
        public async Task<Position?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Positions
                .Include(p => p.Department)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }
 
        /// <summary>
        /// Lấy chức vụ theo Code (chỉ chức vụ hoạt động)
        /// </summary>
        public async Task<Position?> GetByCodeAsync(
            string code,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;
 
            return await _dbContext.Positions
                .Include(p => p.Department)
                .FirstOrDefaultAsync(
                    p => p.Code == code.ToUpper() && p.IsActive,
                    cancellationToken);
        }
 
        /// <summary>
        /// Kiểm tra Code đã tồn tại (chỉ trong chức vụ hoạt động)
        /// </summary>
        public async Task<bool> CodeExistsAsync(
            string code,
            Guid? excludeId = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(code))
                return false;
 
            var query = _dbContext.Positions
                .Where(p => p.Code == code.ToUpper() && p.IsActive);
 
            if (excludeId.HasValue)
                query = query.Where(p => p.Id != excludeId.Value);
 
            return await query.AnyAsync(cancellationToken);
        }
 
        /// <summary>
        /// Lấy số lượng nhân viên có chức vụ này
        /// </summary>
        public async Task<int> GetEmployeeCountAsync(
            Guid positionId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.EmployeeProfiles
                .Where(ep => ep.PositionId == positionId && ep.IsActive)
                .CountAsync(cancellationToken);
        }
 
        /// <summary>
        /// Thêm chức vụ mới vào repository
        /// </summary>
        public void Add(Position position)
        {
            if (position == null)
                throw new ArgumentNullException(nameof(position));
 
            _dbContext.Positions.Add(position);
        }
 
        /// <summary>
        /// Cập nhật chức vụ
        /// </summary>
        public void Update(Position position)
        {
            if (position == null)
                throw new ArgumentNullException(nameof(position));
 
            _dbContext.Positions.Update(position);
        }
 
        /// <summary>
        /// Xóa chức vụ (hard delete - chỉ nên dùng trong trường hợp đặc biệt)
        /// </summary>
        public void Delete(Position position)
        {
            if (position == null)
                throw new ArgumentNullException(nameof(position));
 
            _dbContext.Positions.Remove(position);
        }
}