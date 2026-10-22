using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Application.Repositories;

/// <summary>
/// Repository cho AuditLog — nhật ký kiểm toán hệ thống.
/// Hỗ trợ tra cứu theo 3 module nghiệp vụ chính:
/// HRM, ProjectManagement, Security.
/// </summary>
public interface IAuditLogRepository
{
    // ──────────────────────────────────────────────────────────────
    // GHI LOG
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Thêm một bản ghi AuditLog mới.
    /// </summary>
    Task AddAsync(
        AuditLog auditLog,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Thêm nhiều bản ghi AuditLog cùng lúc (bulk insert trong 1 transaction).
    /// </summary>
    Task AddRangeAsync(
        IEnumerable<AuditLog> auditLogs,
        CancellationToken cancellationToken = default);

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN THEO ENTITY
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Lấy toàn bộ lịch sử thay đổi của một entity cụ thể.
    /// Ví dụ: xem lịch sử thay đổi của task #123, user #456...
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetByEntityAsync(
        AuditEntityType entityType,
        Guid entityId,
        CancellationToken cancellationToken = default);

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN THEO NGƯỜI THỰC HIỆN
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Lấy tất cả log của một người thực hiện trong khoảng thời gian.
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetByActorAsync(
        Guid userId,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy tất cả log liên quan đến một nhân viên bị tác động.
    /// Ví dụ: xem ai đã thay đổi thông tin nhân viên B.
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetByAffectedUserAsync(
        Guid affectedUserId,
        CancellationToken cancellationToken = default);

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN THEO MODULE NGHIỆP VỤ
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Lấy log theo module nghiệp vụ (HRM / ProjectManagement / Security).
    /// Hỗ trợ lọc thêm theo action và khoảng thời gian.
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetByModuleAsync(
        AuditModule module,
        AuditAction? action = null,
        DateTime? from = null,
        DateTime? to = null,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default);

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN MODULE HRM — QUẢN LÝ NHÂN SỰ
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Lấy lịch sử thay đổi nhân sự của một nhân viên cụ thể.
    /// Ví dụ: ai đã chuyển nhân viên B từ phòng IT sang Kế toán,
    /// ai đã thay đổi chức vụ của nhân viên B...
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetHrmLogsByEmployeeAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default);

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN MODULE PROJECT — QUẢN LÝ DỰ ÁN / TASK
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Lấy lịch sử thay đổi của một task.
    /// Ví dụ: ai đổi deadline, deadline cũ là gì, deadline mới là gì.
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetTaskHistoryAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy lịch sử thay đổi của một dự án (bao gồm task và thành viên).
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetProjectHistoryAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN MODULE SECURITY — QUYỀN VÀ BẢO MẬT
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Lấy lịch sử thay đổi quyền của một tài khoản.
    /// Ví dụ: ai đã cấp quyền Admin cho tài khoản user@example.com.
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetSecurityLogsByUserAsync(
        Guid targetUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy lịch sử thay đổi cấu hình của một Role.
    /// Ví dụ: ai đã thêm/xóa permission khỏi Role "Manager".
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetRoleHistoryAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN THEO CORRELATION (TRANSACTION)
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Lấy tất cả log trong cùng một transaction/nghiệp vụ.
    /// Dùng để hiển thị chi tiết một thao tác phức hợp.
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetByCorrelationIdAsync(
        Guid correlationId,
        CancellationToken cancellationToken = default);
}
