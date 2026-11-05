using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Audit;

/// <summary>
/// Nhật ký kiểm toán hệ thống — lưu lại toàn bộ hành động quan trọng
/// theo 3 module nghiệp vụ chính:
/// <list type="bullet">
///   <item>HRM – Quản lý nhân sự</item>
///   <item>ProjectManagement – Quản lý dự án và công việc</item>
///   <item>Security – Quản lý quyền và bảo mật</item>
/// </list>
/// </summary>
public sealed class AuditLog : BaseEntity
{
    private AuditLog()
    {
    }

    private AuditLog(
        Guid? userId,
        AuditModule module,
        AuditEntityType entityType,
        Guid entityId,
        AuditAction action,
        string description,
        string? oldValues,
        string? newValues,
        string? ipAddress,
        string? userAgent,
        Guid? affectedUserId,
        Guid correlationId)
    {
        UserId = userId ?? Guid.Empty;

        Module = module;

        EntityType = entityType;

        EntityId = entityId;

        Action = action;

        Description = description;

        OldValues = oldValues;

        NewValues = newValues;

        IpAddress = ipAddress;

        UserAgent = userAgent;

        AffectedUserId = affectedUserId;

        CorrelationId = correlationId;

        CreatedAt = DateTime.UtcNow;
    }

    // ──────────────────────────────────────────────────────────────
    // THÔNG TIN NGƯỜI THỰC HIỆN
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Id người thực hiện hành động.
    /// </summary>
    public Guid UserId { get; private set; }

    /// <summary>
    /// Id người dùng bị tác động (nếu khác với người thực hiện).
    /// Ví dụ: Admin A chuyển nhân viên B → AffectedUserId = Id của B.
    /// </summary>
    public Guid? AffectedUserId { get; private set; }

    // ──────────────────────────────────────────────────────────────
    // PHÂN LOẠI NGHIỆP VỤ
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Module nghiệp vụ: HRM | ProjectManagement | Security | Authentication | System.
    /// </summary>
    public AuditModule Module { get; private set; }

    /// <summary>
    /// Loại Entity bị tác động.
    /// Ví dụ: User, Employee, Task, Role, Permission…
    /// </summary>
    public AuditEntityType EntityType { get; private set; }

    /// <summary>
    /// Id của Entity bị tác động.
    /// </summary>
    public Guid EntityId { get; private set; }

    /// <summary>
    /// Hành động cụ thể được thực hiện.
    /// Ví dụ: ChangeDepartment, AssignRole, ChangeDeadline…
    /// </summary>
    public AuditAction Action { get; private set; }

    // ──────────────────────────────────────────────────────────────
    // NỘI DUNG LOG
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Mô tả ngắn gọn hành động (human-readable).
    /// Ví dụ: "Chuyển nhân viên Nguyễn Văn A từ phòng IT sang phòng Kế toán"
    /// Ví dụ: "Cấp quyền Admin cho tài khoản user@example.com"
    /// Ví dụ: "Đổi deadline task #123 từ 01/01 sang 15/01"
    /// </summary>
    public string Description { get; private set; } = default!;

    /// <summary>
    /// Giá trị cũ trước khi thay đổi (JSON).
    /// Null nếu là hành động tạo mới.
    /// </summary>
    public string? OldValues { get; private set; }

    /// <summary>
    /// Giá trị mới sau khi thay đổi (JSON).
    /// Null nếu là hành động xóa.
    /// </summary>
    public string? NewValues { get; private set; }

    // ──────────────────────────────────────────────────────────────
    // THÔNG TIN KỸ THUẬT
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Địa chỉ IP của người thực hiện.
    /// </summary>
    public string? IpAddress { get; private set; }

    /// <summary>
    /// User-Agent của trình duyệt / client.
    /// </summary>
    public string? UserAgent { get; private set; }

    /// <summary>
    /// Dùng để liên kết nhiều AuditLog trong cùng một transaction/nghiệp vụ.
    /// Ví dụ: Một lần chuyển phòng ban có thể sinh ra nhiều log con.
    /// </summary>
    public Guid CorrelationId { get; private set; }

    /// <summary>
    /// Thời điểm tạo log (UTC).
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    // ──────────────────────────────────────────────────────────────
    // FACTORY METHODS
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Tạo một bản ghi AuditLog mới với đầy đủ thông tin.
    /// </summary>
    public static Result<AuditLog> Create(
        Guid? userId,
        AuditModule module,
        AuditEntityType entityType,
        Guid entityId,
        AuditAction action,
        string description,
        string? oldValues = null,
        string? newValues = null,
        string? ipAddress = null,
        string? userAgent = null,
        Guid? affectedUserId = null,
        Guid? correlationId = null)
    {
        if (userId == Guid.Empty)
            return Result.Failure<AuditLog>(CommonErrors.Validation);

        if (entityId == Guid.Empty)
            return Result.Failure<AuditLog>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure<AuditLog>(CommonErrors.Validation);

        return Result.Success(
            new AuditLog(
                userId,
                module,
                entityType,
                entityId,
                action,
                description.Trim(),
                oldValues,
                newValues,
                ipAddress,
                userAgent,
                affectedUserId,
                correlationId ?? Guid.NewGuid()));
    }

    // ──────────────────────────────────────────────────────────────
    // CONVENIENCE FACTORY — MODULE HRM
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Tạo log cho module Quản lý nhân sự (HRM).
    /// Ví dụ: chuyển phòng ban, thay đổi chức vụ, khóa tài khoản.
    /// </summary>
    public static Result<AuditLog> CreateHrmLog(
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
        Guid? correlationId = null)
        => Create(
            actorUserId,
            AuditModule.HRM,
            entityType,
            entityId,
            action,
            description,
            oldValues,
            newValues,
            ipAddress,
            userAgent,
            affectedUserId,
            correlationId);

    // ──────────────────────────────────────────────────────────────
    // CONVENIENCE FACTORY — MODULE PROJECT MANAGEMENT
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Tạo log cho module Quản lý dự án và công việc.
    /// Ví dụ: đổi deadline, thay đổi trạng thái, gán/bỏ gán task.
    /// </summary>
    public static Result<AuditLog> CreateProjectLog(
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
        Guid? correlationId = null)
        => Create(
            actorUserId,
            AuditModule.ProjectManagement,
            entityType,
            entityId,
            action,
            description,
            oldValues,
            newValues,
            ipAddress,
            userAgent,
            affectedUserId,
            correlationId);

    // ──────────────────────────────────────────────────────────────
    // CONVENIENCE FACTORY — MODULE SECURITY
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Tạo log cho module Quản lý quyền và bảo mật.
    /// Ví dụ: gán/thu hồi role, thêm/xóa permission, cấp quyền admin.
    /// </summary>
    public static Result<AuditLog> CreateSecurityLog(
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
        Guid? correlationId = null)
        => Create(
            actorUserId,
            AuditModule.Security,
            entityType,
            entityId,
            action,
            description,
            oldValues,
            newValues,
            ipAddress,
            userAgent,
            affectedUserId,
            correlationId);
}