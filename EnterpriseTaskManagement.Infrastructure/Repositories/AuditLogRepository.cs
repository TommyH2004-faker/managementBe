using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _context;
    private readonly IProjectAccessService _projectAccess;
    private readonly ICurrentUser _currentUser;

    public AuditLogRepository(
        ApplicationDbContext context,
        IProjectAccessService projectAccess,
        ICurrentUser currentUser)
    {
        _context = context;
        _projectAccess = projectAccess;
        _currentUser = currentUser;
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

     public async Task<(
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
    CancellationToken cancellationToken = default)
{
    var scopedProjectIds = _projectAccess
        .ApplyScope(_context.Projects)
        .Select(project => project.Id);
    var hasFullAccess = _currentUser.IsAdmin ||
        _currentUser.Roles.Any(role =>
            role.Equals("Auditor", StringComparison.OrdinalIgnoreCase));

    var query = _context.AuditLogs
        .AsNoTracking()
        .Where(log =>
            hasFullAccess ||
            scopedProjectIds.Contains(log.EntityId) ||
            _context.TaskItems.Any(task =>
                task.Id == log.EntityId &&
                scopedProjectIds.Contains(task.ProjectId)));

    if (module.HasValue)
        query = query.Where(x => x.Module == module.Value);

    if (action.HasValue)
        query = query.Where(x => x.Action == action.Value);

    if (entityType.HasValue)
        query = query.Where(x => x.EntityType == entityType.Value);

    if (userId.HasValue)
        query = query.Where(x => x.UserId == userId.Value);

    if (fromDate.HasValue)
        query = query.Where(x => x.CreatedAt >= fromDate.Value);

    if (toDate.HasValue)
        query = query.Where(x => x.CreatedAt <= toDate.Value);

    if (!string.IsNullOrWhiteSpace(search))
    {
        var keyword = search.Trim();

        query = query.Where(x =>
            (x.Description != null &&
             x.Description.Contains(keyword)) ||
            (x.IpAddress != null &&
             x.IpAddress.Contains(keyword)) ||
            (x.UserAgent != null &&
             x.UserAgent.Contains(keyword)));
    }

    var totalCount = await query.CountAsync(cancellationToken);

    query = (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
    {
        "module" => sortDescending
            ? query.OrderByDescending(x => x.Module)
            : query.OrderBy(x => x.Module),

        "action" => sortDescending
            ? query.OrderByDescending(x => x.Action)
            : query.OrderBy(x => x.Action),

        "entitytype" => sortDescending
            ? query.OrderByDescending(x => x.EntityType)
            : query.OrderBy(x => x.EntityType),

        "description" => sortDescending
            ? query.OrderByDescending(x => x.Description)
            : query.OrderBy(x => x.Description),

        "userid" => sortDescending
            ? query.OrderByDescending(x => x.UserId)
            : query.OrderBy(x => x.UserId),

        _ => sortDescending
            ? query.OrderByDescending(x => x.CreatedAt)
            : query.OrderBy(x => x.CreatedAt)
    };

    var items = await query
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync(cancellationToken);

    // Chỉ truy vấn thông tin người dùng thuộc trang hiện tại.
    var userIds = items
        .Select(x => x.UserId)
        .Where(id => id != Guid.Empty)
        .Distinct()
        .ToList();

    var userNames = new Dictionary<Guid, string>();

    if (userIds.Count > 0)
    {
        var users = await _context.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                u.FirstName,
                u.LastName,
                Username = u.Username.Value,
                EmployeeFullName = u.EmployeeProfile != null
                    ? u.EmployeeProfile.FullName
                    : null
            })
            .ToListAsync(cancellationToken);

        foreach (var user in users)
        {
            var name = !string.IsNullOrWhiteSpace(user.EmployeeFullName)
                ? user.EmployeeFullName
                : $"{user.FirstName} {user.LastName}".Trim();

            if (string.IsNullOrWhiteSpace(name))
                name = user.Username;

            if (!string.IsNullOrWhiteSpace(name))
                userNames[user.Id] = name;
        }
    }

    return (items, totalCount, userNames);
}

    public Task<int> CountAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs.AsNoTracking();

        if (fromDate.HasValue)
            query = query.Where(x => x.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(x => x.CreatedAt <= toDate.Value);

        return query.CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<AuditModule, int>>
        CountByModuleAsync(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs.AsNoTracking();

        if (fromDate.HasValue)
            query = query.Where(x => x.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(x => x.CreatedAt <= toDate.Value);

        var rows = await query
            .GroupBy(x => x.Module)
            .Select(g => new
            {
                Module = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(x => x.Module, x => x.Count);
    }

    public async Task<IReadOnlyDictionary<AuditAction, int>>
        CountByActionAsync(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs.AsNoTracking();

        if (fromDate.HasValue)
            query = query.Where(x => x.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(x => x.CreatedAt <= toDate.Value);

        var rows = await query
            .GroupBy(x => x.Action)
            .Select(g => new
            {
                Action = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(x => x.Action, x => x.Count);
    }

    public Task<AuditLog?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.AuditLogs
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }
    public async Task<(AuditLog Log, string? UserName, string? AffectedUserName)?>
    GetDetailByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
{
    var log = await _context.AuditLogs
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    if (log is null)
        return null;

    var userIds = new List<Guid> { log.UserId };

    if (log.AffectedUserId.HasValue)
        userIds.Add(log.AffectedUserId.Value);

    var users = await _context.Users
        .AsNoTracking()
        .Where(u => userIds.Contains(u.Id))
        .Select(u => new
        {
            u.Id,
            u.FirstName,
            u.LastName,
            Username = u.Username.Value,
            EmployeeFullName = u.EmployeeProfile != null
                ? u.EmployeeProfile.FullName
                : null
        })
        .ToListAsync(cancellationToken);

    string? GetDisplayName(Guid? userId)
    {
        if (!userId.HasValue)
            return null;

        var user = users.FirstOrDefault(x => x.Id == userId.Value);

        if (user is null)
            return null;

        if (!string.IsNullOrWhiteSpace(user.EmployeeFullName))
            return user.EmployeeFullName;

        var fullName = $"{user.FirstName} {user.LastName}".Trim();

        return !string.IsNullOrWhiteSpace(fullName)
            ? fullName
            : user.Username;
    }

    return (
        log,
        GetDisplayName(log.UserId),
        GetDisplayName(log.AffectedUserId)
    );
}
}
