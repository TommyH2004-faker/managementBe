using EnterpriseTaskManagement.Application.Abstractions.Logging;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.Logging;

/// <summary>
/// Implementation của IAuditLogger — ghi nhật ký kiểm toán vào database.
/// Hỗ trợ 3 module nghiệp vụ chính: HRM, ProjectManagement, Security.
/// </summary>
public class AuditLogger : IAuditLogger
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AuditLogger> _logger;

    public AuditLogger(
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        ILogger<AuditLogger> logger)
    {
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // ──────────────────────────────────────────────────────────────
    // PHƯƠNG THỨC CŨ (giữ tương thích ngược)
    // ──────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public async Task LogAsync(
        string eventType,
        string message,
        string ipAddress,
        Guid? userId)
    {
        _logger.LogInformation(
            "[AUDIT] {EventType} | User: {UserId} | IP: {IpAddress} | Message: {Message}",
            eventType,
            userId?.ToString() ?? "N/A",
            ipAddress,
            message);

        await Task.CompletedTask;
    }

    // ──────────────────────────────────────────────────────────────
    // MODULE HRM — QUẢN LÝ NHÂN SỰ
    // ──────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public async Task LogHrmAsync(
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
        => await LogAsync(
            actorUserId,
            AuditModule.HRM,
            entityType,
            entityId,
            action,
            description,
            oldValues,
            newValues,
            affectedUserId,
            ipAddress,
            userAgent,
            correlationId);

    // ──────────────────────────────────────────────────────────────
    // MODULE PROJECT MANAGEMENT — QUẢN LÝ DỰ ÁN / CÔNG VIỆC
    // ──────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public async Task LogProjectAsync(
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
        => await LogAsync(
            actorUserId,
            AuditModule.ProjectManagement,
            entityType,
            entityId,
            action,
            description,
            oldValues,
            newValues,
            affectedUserId,
            ipAddress,
            userAgent,
            correlationId);

    // ──────────────────────────────────────────────────────────────
    // MODULE SECURITY — QUẢN LÝ QUYỀN VÀ BẢO MẬT
    // ──────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public async Task LogSecurityAsync(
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
        => await LogAsync(
            actorUserId,
            AuditModule.Security,
            entityType,
            entityId,
            action,
            description,
            oldValues,
            newValues,
            affectedUserId,
            ipAddress,
            userAgent,
            correlationId);

    // ──────────────────────────────────────────────────────────────
    // PHƯƠNG THỨC TỔNG QUÁT
    // ──────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public async Task LogAsync(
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
        Guid? correlationId = null)
    {
        try
        {
            var result = AuditLog.Create(
                actorUserId,
                module,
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

            if (result.IsFailure)
            {
                _logger.LogWarning(
                    "[AUDIT] Failed to create AuditLog entry. Module={Module} Action={Action} EntityId={EntityId}",
                    module, action, entityId);
                return;
            }

            await _auditLogRepository.AddAsync(result.Value);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "[AUDIT] {Module}.{Action} | Actor={ActorUserId} | Entity={EntityType}:{EntityId} | Affected={AffectedUserId} | {Description}",
                module,
                action,
                actorUserId,
                entityType,
                entityId,
                affectedUserId?.ToString() ?? "-",
                description);
        }
        catch (Exception ex)
        {
            // Không để lỗi audit làm fail nghiệp vụ chính
            _logger.LogError(
                ex,
                "[AUDIT] Error writing audit log. Module={Module} Action={Action}",
                module, action);
        }
    }
}