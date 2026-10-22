using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Application.Abstractions.Logging;

/// <summary>
/// Service ghi nhật ký kiểm toán cho 3 module nghiệp vụ chính:
/// HRM, ProjectManagement, Security.
/// Mỗi phương thức tương ứng với một nhóm nghiệp vụ cụ thể.
/// </summary>
public interface IAuditLogger
{
    // ──────────────────────────────────────────────────────────────
    // PHƯƠNG THỨC CŨ (giữ lại tương thích ngược)
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Ghi log xác thực cơ bản (đăng nhập, đăng xuất, đổi mật khẩu).
    /// </summary>
    Task LogAsync(
        string eventType,
        string message,
        string ipAddress,
        Guid? userId);

    // ──────────────────────────────────────────────────────────────
    // MODULE HRM — QUẢN LÝ NHÂN SỰ
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Ghi log nghiệp vụ quản lý nhân sự.
    /// Ví dụ: chuyển nhân viên B từ phòng IT sang phòng Kế toán.
    /// </summary>
    /// <param name="actorUserId">Người thực hiện hành động.</param>
    /// <param name="entityType">Loại entity bị tác động (Employee, User, Department...).</param>
    /// <param name="entityId">Id của entity bị tác động.</param>
    /// <param name="action">Hành động: ChangeDepartment, ChangePosition, LockAccount...</param>
    /// <param name="description">Mô tả ngắn gọn dễ đọc.</param>
    /// <param name="oldValues">Giá trị cũ dạng JSON (nullable).</param>
    /// <param name="newValues">Giá trị mới dạng JSON (nullable).</param>
    /// <param name="affectedUserId">Id nhân viên bị tác động (nếu khác actorUserId).</param>
    /// <param name="ipAddress">Địa chỉ IP.</param>
    /// <param name="userAgent">User-Agent.</param>
    /// <param name="correlationId">Id gom nhóm nhiều log cùng transaction.</param>
    Task LogHrmAsync(
        Guid actorUserId,
        AuditEntityType entityType,
        Guid entityId,
        AuditAction action,
        string description,
        string? oldValues = null,
        string? newValues = null,
        Guid? affectedUserId = null,
        string? ipAddress = null,
        string? userAgent = null,
        Guid? correlationId = null);

    // ──────────────────────────────────────────────────────────────
    // MODULE PROJECT MANAGEMENT — QUẢN LÝ DỰ ÁN VÀ CÔNG VIỆC
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Ghi log nghiệp vụ quản lý dự án và công việc.
    /// Ví dụ: đổi deadline task #123 từ 01/01 sang 15/01.
    /// </summary>
    Task LogProjectAsync(
        Guid actorUserId,
        AuditEntityType entityType,
        Guid entityId,
        AuditAction action,
        string description,
        string? oldValues = null,
        string? newValues = null,
        Guid? affectedUserId = null,
        string? ipAddress = null,
        string? userAgent = null,
        Guid? correlationId = null);

    // ──────────────────────────────────────────────────────────────
    // MODULE SECURITY — QUẢN LÝ QUYỀN VÀ BẢO MẬT
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Ghi log nghiệp vụ quản lý quyền và bảo mật.
    /// Ví dụ: Admin A cấp quyền Admin cho tài khoản user@example.com.
    /// </summary>
    Task LogSecurityAsync(
        Guid actorUserId,
        AuditEntityType entityType,
        Guid entityId,
        AuditAction action,
        string description,
        string? oldValues = null,
        string? newValues = null,
        Guid? affectedUserId = null,
        string? ipAddress = null,
        string? userAgent = null,
        Guid? correlationId = null);

    // ──────────────────────────────────────────────────────────────
    // PHƯƠNG THỨC TỔNG QUÁT
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Ghi log tổng quát cho bất kỳ module nào.
    /// Dùng khi cần linh hoạt chọn module.
    /// </summary>
    Task LogAsync(
        Guid actorUserId,
        AuditModule module,
        AuditEntityType entityType,
        Guid entityId,
        AuditAction action,
        string description,
        string? oldValues = null,
        string? newValues = null,
        Guid? affectedUserId = null,
        string? ipAddress = null,
        string? userAgent = null,
        Guid? correlationId = null);
}