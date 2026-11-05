using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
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

        var query = BuildListQuery(
            search,
            activityType,
            employeeId,
            fromDate,
            toDate);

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

    private IQueryable<ActivityLogListItemDto> BuildListQuery(
        string? search,
        string? activityType,
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var scopedProjectIds = _projectAccess
            .ApplyScope(_context.Projects)
            .Select(project => project.Id);
        var hasFullAccess = _currentUser.IsAdmin ||
            _currentUser.Roles.Any(role =>
                role.Equals("Auditor", StringComparison.OrdinalIgnoreCase));

        var query =
            from log in _context.ActivityLogs.AsNoTracking()
            join employee in _context.EmployeeProfiles.AsNoTracking()
                on log.EmployeeId equals employee.Id into employeeGroup
            from employee in employeeGroup.DefaultIfEmpty()
            where hasFullAccess ||
                  scopedProjectIds.Contains(log.EntityId) ||
                  _context.TaskItems.Any(task =>
                      task.Id == log.EntityId &&
                      scopedProjectIds.Contains(task.ProjectId))
            select new ActivityLogListItemDto
            {
                Id = log.Id,
                CreatedAt = log.CreatedAt,
                EmployeeId = log.EmployeeId,
                EmployeeName = employee != null
                    ? employee.FullName
                    : "Unknown employee",
                EmployeeCode = employee != null
                    ? employee.EmployeeCode
                    : null,
                AvatarUrl = null,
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
        var query = _context.ActivityLogs.AsNoTracking();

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
            .Select(x => x.EmployeeId)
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
        var employees = await _context.EmployeeProfiles
            .AsNoTracking()
            .OrderBy(x => x.FullName)
            .Select(x => new ActivityEmployeeOptionDto
            {
                Id = x.Id,
                FullName = x.FullName,
                EmployeeCode = x.EmployeeCode
            })
            .ToListAsync(cancellationToken);

        var activityTypes = Enum.GetNames(typeof(ActivityType));

        return new ActivityLogFilterOptionsDto
        {
            Employees = employees,
            ActivityTypes = activityTypes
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