using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EnterpriseTaskManagement.API.Common.Health;

public sealed class DatabaseHealthCheck(ApplicationDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await db.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Kết nối PostgreSQL hoạt động bình thường.")
                : HealthCheckResult.Unhealthy("Không thể kết nối tới PostgreSQL.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Lỗi kiểm tra kết nối PostgreSQL.", ex);
        }
    }
}
