using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Domain.Entities.Audit;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IActivityLogRepository
{
    Task<IReadOnlyList<ActivityLog>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ActivityLog activity,
        CancellationToken cancellationToken = default);

    Task<ActivityLogPageDto> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        string? activityType,
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        string? sortBy,
        string? sortDirection,
        CancellationToken cancellationToken = default);

    Task<ActivityLogStatsDto> GetStatsAsync(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);

    Task<ActivityLogFilterOptionsDto> GetFilterOptionsAsync(
        CancellationToken cancellationToken = default);

    Task<ActivityLogUnreadCountDto> GetUnreadCountAsync(
        DateTime? sinceUtc,
        CancellationToken cancellationToken = default);
}