
using EnterpriseTaskManagement.Application.DTOs;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IDashboardRepository
{
    Task<DashboardSummaryDto> GetSummaryAsync(
        CancellationToken cancellationToken = default,
        DateTime? fromDate = null,
        DateTime? toDate = null);
}
