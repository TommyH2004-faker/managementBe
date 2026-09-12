using EnterpriseTaskManagement.Domain.Entities.Organization;
namespace EnterpriseTaskManagement.Application.Repositories;
public interface IPositionRepository
    {
        /// <summary>
        /// Lấy tất cả chức vụ
        /// </summary>
        Task<IEnumerable<Position>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
 
        /// <summary>
        /// Lấy chức vụ theo ID
        /// </summary>
        Task<Position?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
 
        /// <summary>
        /// Lấy chức vụ theo Code
        /// </summary>
        Task<Position?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
 
        /// <summary>
        /// Kiểm tra Code đã tồn tại
        /// </summary>
        Task<bool> CodeExistsAsync(string code, Guid? excludeId = null, CancellationToken cancellationToken = default);
 
        /// <summary>
        /// Lấy số lượng nhân viên có chức vụ này
        /// </summary>
        Task<int> GetEmployeeCountAsync(Guid positionId, CancellationToken cancellationToken = default);
 
        /// <summary>
        /// Thêm chức vụ mới
        /// </summary>
        void Add(Position position);
 
        /// <summary>
        /// Cập nhật chức vụ
        /// </summary>
        void Update(Position position);
 
        /// <summary>
        /// Xóa chức vụ
        /// </summary>
        void Delete(Position position);
    }