using EnterpriseTaskManagement.Domain.Entities.Organization;
using System.Linq.Expressions;

namespace EnterpriseTaskManagement.Application.Repositories
{
    public interface IDepartmentRepository
    {
        /// <summary>
        /// Đếm số lượng department theo điều kiện
        /// </summary>
        Task<int> CountAsync(
            Expression<Func<Department, bool>> predicate,
            CancellationToken cancellationToken);

        /// <summary>
        /// Lấy danh sách department có filter + sort + phân trang
        /// </summary>
        Task<List<Department>> GetPagedAsync(
            Expression<Func<Department, bool>> predicate,
            int skip,
            int take,
            Expression<Func<Department, object>> orderByKeySelector,
            bool ascending = true,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Kiểm tra mã code đã tồn tại
        /// </summary>
        Task<bool> ExistsByCodeAsync(
            string code,
            Guid? excludeId,
            CancellationToken cancellationToken);

        /// <summary>
        /// Kiểm tra tên đã tồn tại
        /// </summary>
        Task<bool> ExistsByNameAsync(
            string name,
            Guid? excludeId,
            CancellationToken cancellationToken);

        /// <summary>
        /// Lấy department theo ID
        /// </summary>
        Task<Department?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

        Task<Department?> GetByCodeAsync(
            string code,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Thêm department
        /// </summary>
        Task AddAsync(
            Department entity,
            CancellationToken cancellationToken);
        /// <summary>
        /// Xóa department
        /// </summary>
        Task DeleteByIdAsync(
            Guid id,
            CancellationToken cancellationToken);
    }
}