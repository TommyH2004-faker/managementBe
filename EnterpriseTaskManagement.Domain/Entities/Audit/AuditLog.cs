using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Audit.Enums;

namespace EnterpriseTaskManagement.Domain.Entities.Audit;

/// <summary>
/// Nhật ký kiểm toán hệ thống.
/// </summary>
public sealed class AuditLog : BaseEntity
{
    private AuditLog()
    {
    }

    private AuditLog(
        Guid userId,
        AuditEntityType entityType,
        Guid entityId,
        AuditAction action,
        string? oldValues,
        string? newValues,
        string? ipAddress,
        string? userAgent)
    {
        UserId = userId;

        EntityType = entityType;

        EntityId = entityId;

        Action = action;

        OldValues = oldValues;

        NewValues = newValues;

        IpAddress = ipAddress;

        UserAgent = userAgent;

        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Người thực hiện.
    /// </summary>
    public Guid UserId { get; private set; }

    /// <summary>
    /// Loại entity.
    /// </summary>
    public AuditEntityType EntityType { get; private set; }
    /// <summary>
    /// Dùng để liên kết các log cùng một transaction.
    /// </summary>
    public Guid CorrelationId { get; private set; }
    /// <summary>
    /// Id entity.
    /// </summary>
    public Guid EntityId { get; private set; }

    /// <summary>
    /// Hành động.
    /// </summary>
    public AuditAction Action { get; private set; }

    /// <summary>
    /// Giá trị trước khi thay đổi (JSON).
    /// </summary>
    public string? OldValues { get; private set; }

    /// <summary>
    /// Giá trị sau khi thay đổi (JSON).
    /// </summary>
    public string? NewValues { get; private set; }

    /// <summary>
    /// Địa chỉ IP.
    /// </summary>
    public string? IpAddress { get; private set; }

    /// <summary>
    /// User Agent.
    /// </summary>
    public string? UserAgent { get; private set; }

    /// <summary>
    /// Thời điểm ghi log.
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    public static Result<AuditLog> Create(
        Guid userId,
        AuditEntityType entityType,
        Guid entityId,
        AuditAction action,
        string? oldValues,
        string? newValues,
        string? ipAddress,
        string? userAgent)
    {
        if (userId == Guid.Empty)
            return Result.Failure<AuditLog>(
                CommonErrors.Validation);

        return Result.Success(
            new AuditLog(
                userId,
                entityType,
                entityId,
                action,
                oldValues,
                newValues,
                ipAddress,
                userAgent));
    }
}