using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class ActivityLogRepository : IActivityLogRepository
{
    private readonly ApplicationDbContext _context;
    private readonly IProjectAccessService _projectAccess;
    private readonly ICurrentUser _currentUser;

    public ActivityLogRepository(
        ApplicationDbContext context,
        IProjectAccessService projectAccess,
        ICurrentUser currentUser)
    {
        _context = context;
        _projectAccess = projectAccess;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ActivityLog>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ActivityLogs
            .AsNoTracking()
            .Where(x => x.EntityId == taskId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        ActivityLog activity,
        CancellationToken cancellationToken = default)
    {
        await _context.ActivityLogs.AddAsync(activity, cancellationToken);
    }

    /// <summary>
    /// Phạm vi xem nhật ký hoạt động:
    /// - Chỉ Admin mới được xem toàn bộ hoạt động trong hệ thống.
    /// - Người dùng không phải Admin chỉ xem được:
    ///   1) Hoạt động do chính mình thực hiện.
    ///   2) Hoạt động cấp dự án thuộc dự án mình quản lý hoặc tham gia.
    ///   3) Hoạt động trên mọi công việc thuộc dự án mình làm PM / Trưởng phòng ban,
    ///      HOẶC hoạt động trên công việc mình trực tiếp tham gia (Assignee / Reporter / Watcher)
    ///      trong các dự án mình là thành viên.
    /// </summary>
    private async Task<IQueryable<ActivityLog>> BuildScopedLogsQueryAsync(
        CancellationToken cancellationToken)
    {
        if (_currentUser.IsAdmin)
        {
            return _context.ActivityLogs.AsNoTracking();
        }

        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
        {
            return _context.ActivityLogs
                .AsNoTracking()
                .Where(_ => false);
        }

        var candidateIds = new List<Guid> { userId };

        if (_currentUser.EmployeeId is Guid claimEmpId &&
            claimEmpId != Guid.Empty &&
            !candidateIds.Contains(claimEmpId))
        {
            candidateIds.Add(claimEmpId);
        }

        var profileId = await _context.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && e.UserId == userId)
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (profileId.HasValue &&
            profileId.Value != Guid.Empty &&
            !candidateIds.Contains(profileId.Value))
        {
            candidateIds.Add(profileId.Value);
        }

        // Các dự án (chưa xóa) mà user là Quản lý dự án hoặc Trưởng phòng ban
        var managedProjectIds = _context.Projects
            .AsNoTracking()
            .Where(p =>
                candidateIds.Contains(p.ManagerId) ||
                _context.Departments.Any(d =>
                    d.Id == p.DepartmentId &&
                    d.IsActive &&
                    d.ManagerUserId.HasValue &&
                    candidateIds.Contains(d.ManagerUserId.Value)))
            .Select(p => p.Id);

        // Các dự án (chưa xóa) mà user là thành viên đang hoạt động
        var memberProjectIds =
            from pm in _context.ProjectMembers.AsNoTracking()
            join p in _context.Projects.AsNoTracking() on pm.ProjectId equals p.Id
            where pm.IsActive && candidateIds.Contains(pm.EmployeeId)
            select pm.ProjectId;

        // Các công việc liên quan đến user (bao gồm cả task vừa xóa mềm để log TaskDeleted vẫn hiển thị)
        var relevantTaskIds = _context.TaskItems
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(task =>
                managedProjectIds.Contains(task.ProjectId) ||
                (memberProjectIds.Contains(task.ProjectId) &&
                 (candidateIds.Contains(task.ReporterId) ||
                  _context.TaskAssignments.Any(a =>
                      a.TaskId == task.Id &&
                      a.IsActive &&
                      candidateIds.Contains(a.EmployeeId)) ||
                  _context.TaskWatchers.Any(w =>
                      w.TaskId == task.Id &&
                      w.IsActive &&
                      candidateIds.Contains(w.EmployeeId)))))
            .Select(task => task.Id);

        return _context.ActivityLogs
            .AsNoTracking()
            .Where(log =>
                log.ActorUserId == userId ||
                (log.EmployeeId.HasValue && candidateIds.Contains(log.EmployeeId.Value)) ||
                managedProjectIds.Contains(log.EntityId) ||
                memberProjectIds.Contains(log.EntityId) ||
                relevantTaskIds.Contains(log.EntityId));
    }

    public async Task<ActivityLogPageDto> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        string? activityType,
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        string? sortBy,
        string? sortDirection,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = await BuildListQueryAsync(
            search,
            activityType,
            employeeId,
            fromDate,
            toDate,
            cancellationToken);

        var totalCount = await query.CountAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)pageSize);

        var descending = !string.Equals(
            sortDirection,
            "asc",
            StringComparison.OrdinalIgnoreCase);

        var normalizedSortBy = (sortBy ?? "CreatedAt").Trim();

        query = normalizedSortBy.ToLowerInvariant() switch
        {
            "title" => descending
                ? query.OrderByDescending(x => x.Title)
                    .ThenByDescending(x => x.CreatedAt)
                : query.OrderBy(x => x.Title)
                    .ThenByDescending(x => x.CreatedAt),

            "activitytype" => descending
                ? query.OrderByDescending(x => x.ActivityType)
                    .ThenByDescending(x => x.CreatedAt)
                : query.OrderBy(x => x.ActivityType)
                    .ThenByDescending(x => x.CreatedAt),

            "employeename" => descending
                ? query.OrderByDescending(x => x.EmployeeName)
                    .ThenByDescending(x => x.CreatedAt)
                : query.OrderBy(x => x.EmployeeName)
                    .ThenByDescending(x => x.CreatedAt),

            _ => descending
                ? query.OrderByDescending(x => x.CreatedAt)
                : query.OrderBy(x => x.CreatedAt)
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new ActivityLogPageDto
        {
            Items = items,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    private async Task<IQueryable<ActivityLogListItemDto>> BuildListQueryAsync(
        string? search,
        string? activityType,
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var scopedLogs = await BuildScopedLogsQueryAsync(cancellationToken);

        var query =
            from log in scopedLogs
            join employee in _context.EmployeeProfiles.AsNoTracking()
                on log.EmployeeId equals employee.Id into employeeGroup
            from employee in employeeGroup.DefaultIfEmpty()
            join actor in _context.Users.AsNoTracking()
                on log.ActorUserId equals actor.Id into actorGroup
            from actor in actorGroup.DefaultIfEmpty()
            select new ActivityLogListItemDto
            {
                Id = log.Id,
                CreatedAt = log.CreatedAt,
                ActorUserId = log.ActorUserId,
                EmployeeId = log.EmployeeId,
                EmployeeName = employee != null
                    ? employee.FullName
                    : (actor != null
                        ? (actor.FirstName + " " + actor.LastName).Trim()
                        : "Hệ thống"),
                EmployeeCode = employee != null
                    ? employee.EmployeeCode
                    : null,
                AvatarUrl = actor != null
                    ? actor.AvatarUrl
                    : null,
                ActivityType = log.ActivityType.ToString(),
                Title = log.Title,
                Description = log.Description,
                EntityId = log.EntityId,
                CorrelationId = log.CorrelationId
            };

        if (employeeId.HasValue)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(activityType)
            && Enum.TryParse<ActivityType>(
                activityType.Trim(),
                true,
                out var parsedType))
        {
            var typeName = parsedType.ToString();
            query = query.Where(x => x.ActivityType == typeName);
        }

        if (fromDate.HasValue)
        {
            var start = EnsureUtc(fromDate.Value);
            query = query.Where(x => x.CreatedAt >= start);
        }

        if (toDate.HasValue)
        {
            var end = EnsureUtc(toDate.Value);
            query = query.Where(x => x.CreatedAt <= end);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();

            query = query.Where(x =>
                x.EmployeeName.Contains(term)
                || (x.EmployeeCode != null
                    && x.EmployeeCode.Contains(term))
                || x.Title.Contains(term)
                || x.Description.Contains(term));
        }

        return query;
    }

    public async Task<ActivityLogStatsDto> GetStatsAsync(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildScopedLogsQueryAsync(cancellationToken);

        if (fromDate.HasValue)
        {
            var start = EnsureUtc(fromDate.Value);
            query = query.Where(x => x.CreatedAt >= start);
        }

        if (toDate.HasValue)
        {
            var end = EnsureUtc(toDate.Value);
            query = query.Where(x => x.CreatedAt <= end);
        }

        var total = await query.CountAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var tomorrowStart = todayStart.AddDays(1);

        var todayQuery = query.Where(x =>
            x.CreatedAt >= todayStart
            && x.CreatedAt < tomorrowStart);

        var today = await todayQuery.CountAsync(cancellationToken);

        var byActivityType = await query
            .GroupBy(x => x.ActivityType)
            .Select(group => new
            {
                ActivityType = group.Key,
                Count = group.Count()
            })
            .ToListAsync(cancellationToken);

        var activeEmployeeCount = await query
            .Select(x => x.ActorUserId)
            .Distinct()
            .CountAsync(cancellationToken);

        return new ActivityLogStatsDto
        {
            Total = total,
            Today = today,
            ByActivityType = byActivityType.ToDictionary(
                x => x.ActivityType.ToString(),
                x => x.Count),
            ActiveEmployeeCount = activeEmployeeCount
        };
    }

    public async Task<ActivityLogFilterOptionsDto> GetFilterOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        List<ActivityEmployeeOptionDto> employees;

        if (_currentUser.IsAdmin)
        {
            employees = await _context.EmployeeProfiles
                .AsNoTracking()
                .OrderBy(x => x.FullName)
                .Select(x => new ActivityEmployeeOptionDto
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    EmployeeCode = x.EmployeeCode
                })
                .ToListAsync(cancellationToken);
        }
        else
        {
            var scopedLogs = await BuildScopedLogsQueryAsync(cancellationToken);

            var scopedEmployeeIds = scopedLogs
                .Where(x => x.EmployeeId.HasValue)
                .Select(x => x.EmployeeId!.Value)
                .Distinct();

            employees = await _context.EmployeeProfiles
                .AsNoTracking()
                .Where(x => scopedEmployeeIds.Contains(x.Id))
                .OrderBy(x => x.FullName)
                .Select(x => new ActivityEmployeeOptionDto
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    EmployeeCode = x.EmployeeCode
                })
                .ToListAsync(cancellationToken);
        }

        var activityTypes = Enum.GetNames(typeof(ActivityType));

        return new ActivityLogFilterOptionsDto
        {
            Employees = employees,
            ActivityTypes = activityTypes
        };
    }

    public async Task<ActivityLogUnreadCountDto> GetUnreadCountAsync(
        DateTime? sinceUtc,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildScopedLogsQueryAsync(cancellationToken);

        var cutoff = sinceUtc.HasValue
            ? EnsureUtc(sinceUtc.Value)
            : DateTime.UtcNow.AddHours(-24);

        query = query.Where(x => x.CreatedAt > cutoff);

        // Không tính hành động do chính người dùng hiện tại vừa thực hiện vào badge thông báo mới
        if (_currentUser.UserId is Guid currentUserId && currentUserId != Guid.Empty)
        {
            query = query.Where(x => x.ActorUserId != currentUserId);
        }

        var count = await query.CountAsync(cancellationToken);
        var latestCreatedAt = count > 0
            ? await query
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => (DateTime?)x.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        return new ActivityLogUnreadCountDto
        {
            Count = count,
            LatestCreatedAt = latestCreatedAt
        };
    }

    private static DateTime EnsureUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}
