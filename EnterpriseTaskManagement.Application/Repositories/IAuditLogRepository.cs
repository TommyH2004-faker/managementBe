
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Application.Repositories;

/// <summary>
/// Repository cho AuditLog — nhật ký kiểm toán hệ thống.
/// Hỗ trợ truy vấn lịch sử nghiệp vụ và trang quản trị Audit Logs.
/// </summary>
public interface IAuditLogRepository
{
    // ============================================================
    // GHI LOG
    // ============================================================

    Task AddAsync(
        AuditLog auditLog,
        CancellationToken cancellationToken = default);

    Task AddRangeAsync(
        IEnumerable<AuditLog> auditLogs,
        CancellationToken cancellationToken = default);

    // ============================================================
    // TRUY VẤN THEO ENTITY
    // ============================================================

    Task<IReadOnlyList<AuditLog>> GetByEntityAsync(
        AuditEntityType entityType,
        Guid entityId,
        CancellationToken cancellationToken = default);

    // ============================================================
    // TRUY VẤN THEO NGƯỜI THỰC HIỆN
    // ============================================================

    Task<IReadOnlyList<AuditLog>> GetByActorAsync(
        Guid userId,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLog>> GetByAffectedUserAsync(
        Guid affectedUserId,
        CancellationToken cancellationToken = default);

    // ============================================================
    // TRUY VẤN THEO MODULE
    // ============================================================

    Task<IReadOnlyList<AuditLog>> GetByModuleAsync(
        AuditModule module,
        AuditAction? action = null,
        DateTime? from = null,
        DateTime? to = null,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default);

    // ============================================================
    // HRM
    // ============================================================

    Task<IReadOnlyList<AuditLog>> GetHrmLogsByEmployeeAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default);

    // ============================================================
    // PROJECT MANAGEMENT
    // ============================================================

    Task<IReadOnlyList<AuditLog>> GetTaskHistoryAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLog>> GetProjectHistoryAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    // ============================================================
    // SECURITY
    // ============================================================

    Task<IReadOnlyList<AuditLog>> GetSecurityLogsByUserAsync(
        Guid targetUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLog>> GetRoleHistoryAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);

    // ============================================================
    // CORRELATION / TRANSACTION
    // ============================================================

    Task<IReadOnlyList<AuditLog>> GetByCorrelationIdAsync(
        Guid correlationId,
        CancellationToken cancellationToken = default);

    // ============================================================
    // TRANG QUẢN TRỊ AUDIT LOGS
    // ============================================================

    /// <summary>
    /// Truy vấn danh sách AuditLog có tìm kiếm, lọc và phân trang.
    /// Search áp dụng trên các trường nội dung log được triển khai
    /// trong repository.
    /// </summary>
    Task<(
    IReadOnlyList<AuditLog> Items,
    int TotalCount,
    IReadOnlyDictionary<Guid, string> UserNames
)> GetPagedAsync(
    string? search,
    AuditModule? module,
    AuditAction? action,
    AuditEntityType? entityType,
    Guid? userId,
    DateTime? fromDate,
    DateTime? toDate,
    int pageNumber,
    int pageSize,
    string? sortBy,
    bool sortDescending,
    CancellationToken cancellationToken = default);

    /// <summary>
    /// Đếm tổng số log trong khoảng thời gian.
    /// Không truyền thời gian nghĩa là không giới hạn theo thời gian.
    /// </summary>
    Task<int> CountAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Đếm số log theo module trong khoảng thời gian.
    /// </summary>
    Task<IReadOnlyDictionary<AuditModule, int>> CountByModuleAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Đếm số log theo action trong khoảng thời gian.
    /// </summary>
    Task<IReadOnlyDictionary<AuditAction, int>> CountByActionAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy một bản ghi theo ID để xem chi tiết.
    /// </summary>
    Task<AuditLog?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
   Task<(AuditLog Log, string? UserName, string? AffectedUserName)?>
        GetDetailByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);
}