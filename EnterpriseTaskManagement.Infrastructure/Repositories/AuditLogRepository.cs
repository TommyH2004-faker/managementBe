using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _context;

    public AuditLogRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // ──────────────────────────────────────────────────────────────
    // GHI LOG
    // ──────────────────────────────────────────────────────────────

    public async Task AddAsync(
        AuditLog auditLog,
        CancellationToken cancellationToken = default)
    {
        await _context.AuditLogs.AddAsync(auditLog, cancellationToken);
    }

    public async Task AddRangeAsync(
        IEnumerable<AuditLog> auditLogs,
        CancellationToken cancellationToken = default)
    {
        await _context.AuditLogs.AddRangeAsync(auditLogs, cancellationToken);
    }

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN THEO ENTITY
    // ──────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<AuditLog>> GetByEntityAsync(
        AuditEntityType entityType,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Where(x => x.EntityType == entityType && x.EntityId == entityId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN THEO NGƯỜI THỰC HIỆN
    // ──────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<AuditLog>> GetByActorAsync(
        Guid userId,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs
            .Where(x => x.UserId == userId);

        if (from.HasValue)
            query = query.Where(x => x.CreatedAt >= from.Value);

        if (to.HasValue)
            query = query.Where(x => x.CreatedAt <= to.Value);

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLog>> GetByAffectedUserAsync(
        Guid affectedUserId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Where(x => x.AffectedUserId == affectedUserId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN THEO MODULE NGHIỆP VỤ
    // ──────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<AuditLog>> GetByModuleAsync(
        AuditModule module,
        AuditAction? action = null,
        DateTime? from = null,
        DateTime? to = null,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs
            .Where(x => x.Module == module);

        if (action.HasValue)
            query = query.Where(x => x.Action == action.Value);

        if (from.HasValue)
            query = query.Where(x => x.CreatedAt >= from.Value);

        if (to.HasValue)
            query = query.Where(x => x.CreatedAt <= to.Value);

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN MODULE HRM — QUẢN LÝ NHÂN SỰ
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Lấy toàn bộ lịch sử nhân sự liên quan đến một nhân viên.
    /// Bao gồm: chuyển phòng ban, đổi chức vụ, khóa/mở khóa tài khoản,
    /// cập nhật hồ sơ — dù nhân viên đó là người thực hiện hay bị tác động.
    /// </summary>
    public async Task<IReadOnlyList<AuditLog>> GetHrmLogsByEmployeeAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Where(x =>
                x.Module == AuditModule.HRM
                && (x.EntityId == employeeId || x.AffectedUserId == employeeId))
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN MODULE PROJECT — QUẢN LÝ DỰ ÁN / TASK
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Lấy lịch sử thay đổi của một task.
    /// Truy vấn này giúp biết: ai đổi deadline, deadline cũ/mới là gì,
    /// ai thay đổi trạng thái, ai gán/bỏ gán nhân viên.
    /// </summary>
    public async Task<IReadOnlyList<AuditLog>> GetTaskHistoryAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Where(x =>
                x.Module == AuditModule.ProjectManagement
                && x.EntityType == AuditEntityType.Task
                && x.EntityId == taskId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lấy lịch sử thay đổi của một dự án, bao gồm:
    /// - Thay đổi trực tiếp lên Project
    /// - Thay đổi thành viên (ProjectMember)
    /// - Thay đổi task thuộc dự án (không bao gồm — dùng GetTaskHistoryAsync)
    /// </summary>
    public async Task<IReadOnlyList<AuditLog>> GetProjectHistoryAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Where(x =>
                x.Module == AuditModule.ProjectManagement
                && (
                    (x.EntityType == AuditEntityType.Project && x.EntityId == projectId)
                    || (x.EntityType == AuditEntityType.ProjectMember && x.EntityId == projectId)
                ))
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN MODULE SECURITY — QUYỀN VÀ BẢO MẬT
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Lấy lịch sử thay đổi quyền của một tài khoản.
    /// Ví dụ: ai đã cấp quyền Admin, ai đã gán Role, khi nào.
    /// </summary>
    public async Task<IReadOnlyList<AuditLog>> GetSecurityLogsByUserAsync(
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Where(x =>
                x.Module == AuditModule.Security
                && (x.EntityId == targetUserId || x.AffectedUserId == targetUserId))
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lấy lịch sử thay đổi cấu hình của một Role:
    /// ai thêm permission, ai xóa permission, ai đổi tên role.
    /// </summary>
    public async Task<IReadOnlyList<AuditLog>> GetRoleHistoryAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Where(x =>
                x.Module == AuditModule.Security
                && (
                    (x.EntityType == AuditEntityType.Role && x.EntityId == roleId)
                    || (x.EntityType == AuditEntityType.RolePermission && x.EntityId == roleId)
                ))
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // ──────────────────────────────────────────────────────────────
    // TRUY VẤN THEO CORRELATION (TRANSACTION)
    // ──────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<AuditLog>> GetByCorrelationIdAsync(
        Guid correlationId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Where(x => x.CorrelationId == correlationId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
