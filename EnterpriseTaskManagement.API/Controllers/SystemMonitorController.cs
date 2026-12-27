using System.Diagnostics;
using EnterpriseTaskManagement.API.Hubs;
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("api/v1/system")]
[Authorize(Roles = "SUPER_ADMIN")]
public sealed class SystemMonitorController : ApiController
{
    private readonly ApplicationDbContext _db;
    private readonly IChatConnectionTracker _connectionTracker;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public SystemMonitorController(
        ApplicationDbContext db,
        IChatConnectionTracker connectionTracker,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _db = db;
        _connectionTracker = connectionTracker;
        _configuration = configuration;
        _environment = environment;
    }

    [HttpGet("health-summary")]
    public async Task<IActionResult> GetHealthSummary(CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        // 1. Database ping & size
        var dbHealthy = false;
        double dbLatencyMs = 0;
        double dbSizeMb = 0;
        var sw = Stopwatch.StartNew();
        try
        {
            if (_db.Database.IsRelational())
            {
                await _db.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);
                sw.Stop();
                dbHealthy = true;
                dbLatencyMs = Math.Round(sw.Elapsed.TotalMilliseconds, 1);

                try
                {
                    var bytesList = await _db.Database
                        .SqlQueryRaw<long>("SELECT pg_database_size(current_database()) AS \"Value\"")
                        .ToListAsync(cancellationToken);
                    if (bytesList.Count > 0)
                    {
                        dbSizeMb = Math.Round(bytesList[0] / (1024d * 1024d), 2);
                    }
                }
                catch
                {
                    dbSizeMb = 0;
                }
            }
            else
            {
                dbHealthy = await _db.Database.CanConnectAsync(cancellationToken);
                sw.Stop();
                dbLatencyMs = Math.Round(sw.Elapsed.TotalMilliseconds, 1);
            }
        }
        catch
        {
            sw.Stop();
            dbHealthy = false;
            dbLatencyMs = Math.Round(sw.Elapsed.TotalMilliseconds, 1);
        }

        // 2. Outbox Queue Summary
        var outboxStats = await _db.OutboxMessages
            .AsNoTracking()
            .GroupBy(m => m.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int CountStatus(string status) =>
            outboxStats.FirstOrDefault(x => string.Equals(x.Status, status, StringComparison.OrdinalIgnoreCase))?.Count ?? 0;

        var pendingCount = CountStatus("Pending");
        var processingCount = CountStatus("Processing");
        var completedCount = CountStatus("Completed");
        var failedCount = CountStatus("Failed");
        var deadLetterCount = CountStatus("DeadLetter");

        var recentOutboxIssues = await _db.OutboxMessages
            .AsNoTracking()
            .Where(m => m.Status == "Failed" || m.Status == "DeadLetter")
            .OrderByDescending(m => m.OccurredOn)
            .Take(10)
            .Select(m => new
            {
                m.Id,
                m.EventType,
                m.Status,
                m.RetryCount,
                m.OccurredOn,
                m.NextRetryAt,
                m.Error
            })
            .ToListAsync(cancellationToken);

        var formattedIssues = recentOutboxIssues.Select(m => new
        {
            m.Id,
            eventName = ExtractShortEventName(m.EventType),
            m.Status,
            m.RetryCount,
            occurredAtVn = m.OccurredOn.Add(VietnamTime.Offset).ToString("dd/MM/yyyy HH:mm:ss"),
            nextRetryAtVn = m.NextRetryAt.HasValue
                ? m.NextRetryAt.Value.Add(VietnamTime.Offset).ToString("dd/MM/yyyy HH:mm:ss")
                : null,
            error = string.IsNullOrWhiteSpace(m.Error)
                ? null
                : (m.Error.Length > 240 ? m.Error[..240] + "…" : m.Error)
        }).ToList();

        // 3. Process / Runtime Metrics
        using var process = Process.GetCurrentProcess();
        var startedAtUtc = process.StartTime.ToUniversalTime();
        var uptimeSeconds = Math.Max(0, (long)(nowUtc - startedAtUtc).TotalSeconds);
        var workingSetMb = Math.Round(process.WorkingSet64 / (1024d * 1024d), 1);
        var gcHeapMb = Math.Round(GC.GetTotalMemory(forceFullCollection: false) / (1024d * 1024d), 1);

        // 4. SignalR Online Users
        var onlineUsersCount = _connectionTracker.GetOnlineUsers().Count;

        // 5. Integration Statuses (booleans only — never expose secrets/tokens)
        var integrations = new
        {
            openTelemetryEnabled = !string.IsNullOrWhiteSpace(_configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]),
            emailSmtpConfigured =
                !string.IsNullOrWhiteSpace(_configuration["EmailSettings:Host"]) &&
                !string.IsNullOrWhiteSpace(_configuration["EmailSettings:Username"]) &&
                !string.IsNullOrWhiteSpace(_configuration["EmailSettings:Password"]),
            cloudinaryConfigured =
                !string.IsNullOrWhiteSpace(_configuration["Cloudinary:CloudName"]) &&
                !string.IsNullOrWhiteSpace(_configuration["Cloudinary:ApiKey"]) &&
                !string.IsNullOrWhiteSpace(_configuration["Cloudinary:ApiSecret"]),
            geminiAiConfigured = !string.IsNullOrWhiteSpace(_configuration["AI:Gemini:ApiKey"]),
            webPushEnabled = bool.TryParse(_configuration["WebPush:Enabled"], out var wp) && wp
        };

        var overallStatus = !dbHealthy
            ? "Unhealthy"
            : deadLetterCount > 0 || failedCount > 0
                ? "Degraded"
                : "Healthy";

        return Ok(new
        {
            isSuccess = true,
            statusCode = StatusCodes.Status200OK,
            message = "Lấy thông tin giám sát hệ thống thành công",
            traceId = HttpContext.TraceIdentifier,
            data = new
            {
                overallStatus,
                checkedAtUtc = nowUtc,
                checkedAtVn = nowUtc.Add(VietnamTime.Offset).ToString("dd/MM/yyyy HH:mm:ss"),
                runtime = new
                {
                    environment = _environment.EnvironmentName,
                    appVersion = _configuration["APP_VERSION"] ?? "local",
                    dotNetVersion = Environment.Version.ToString(),
                    workingSetMb,
                    gcHeapMb,
                    uptimeSeconds,
                    startedAtVn = startedAtUtc.Add(VietnamTime.Offset).ToString("dd/MM/yyyy HH:mm:ss")
                },
                database = new
                {
                    healthy = dbHealthy,
                    latencyMs = dbLatencyMs,
                    sizeMb = dbSizeMb
                },
                realtime = new
                {
                    onlineUsersCount
                },
                outbox = new
                {
                    pending = pendingCount,
                    processing = processingCount,
                    completed = completedCount,
                    failed = failedCount,
                    deadLetter = deadLetterCount,
                    total = pendingCount + processingCount + completedCount + failedCount + deadLetterCount,
                    recentIssues = formattedIssues
                },
                integrations
            }
        });
    }

    private static string ExtractShortEventName(string? eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
            return "UnknownEvent";
        var beforeComma = eventType.Split(',')[0].Trim();
        var lastDot = beforeComma.LastIndexOf('.');
        return lastDot >= 0 && lastDot < beforeComma.Length - 1
            ? beforeComma[(lastDot + 1)..]
            : beforeComma;
    }
}
