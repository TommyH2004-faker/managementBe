using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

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
        string? userAgent,
        Guid correlationId)
    {
        UserId = userId;

        EntityType = entityType;

        EntityId = entityId;

        Action = action;

        OldValues = oldValues;

        NewValues = newValues;

        IpAddress = ipAddress;

        UserAgent = userAgent;

        CorrelationId = correlationId;

        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Người thực hiện.
    /// </summary>
    public Guid UserId { get; private set; }

    /// <summary>
    /// Loại Entity.
    /// </summary>
    public AuditEntityType EntityType { get; private set; }

    /// <summary>
    /// Dùng để liên kết nhiều AuditLog trong cùng một transaction.
    /// </summary>
    public Guid CorrelationId { get; private set; }

    /// <summary>
    /// Entity bị tác động.
    /// </summary>
    public Guid EntityId { get; private set; }

    /// <summary>
    /// Hành động.
    /// </summary>
    public AuditAction Action { get; private set; }

    /// <summary>
    /// Giá trị cũ (JSON).
    /// </summary>
    public string? OldValues { get; private set; }

    /// <summary>
    /// Giá trị mới (JSON).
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
    /// Thời điểm tạo log.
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
        string? userAgent,
        Guid? correlationId = null)
    {
        if (userId == Guid.Empty)
            return Result.Failure<AuditLog>(
                CommonErrors.Validation);

        if (entityId == Guid.Empty)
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
                userAgent,
                correlationId ?? Guid.NewGuid()));
    }
}