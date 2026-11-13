
using EnterpriseTaskManagement.Application.DTOs;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IDashboardRepository
{
    Task<DashboardSummaryDto> GetSummaryAsync(
        CancellationToken cancellationToken = default,
        DateTime? fromDate = null,
        DateTime? toDate = null);

    Task<DashboardWeeklyTrendResponse> GetWeeklyTrendAsync(
        CancellationToken cancellationToken = default,
        int numberOfWeeks = 4,
        DateTime? fromDate = null,
        DateTime? toDate = null);
}
