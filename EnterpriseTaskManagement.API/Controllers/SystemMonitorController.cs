using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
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
    private static readonly Regex LogLineRegex = new(
        @"^(?<ts>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} [+-]\d{2}:\d{2}) \[(?<lvl>[A-Z]{3})\] \[(?<trace>[^\]]*)\] (?<msg>.*)$",
        RegexOptions.Compiled);

    private static readonly Regex SensitiveTokenRegex = new(
        @"(access_token|password|secret|authorization)=([^&\s""']+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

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
        var nowVn = nowUtc.Add(VietnamTime.Offset);

        // 1. Database ping, size & active connections
        var dbHealthy = false;
        double dbLatencyMs = 0;
        double dbSizeMb = 0;
        int dbActiveConnections = 0;
        int dbMaxConnections = 0;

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
                        dbSizeMb = Math.Round(bytesList[0] / (1024d * 1024d), 2);
                }
                catch { dbSizeMb = 0; }

                try
                {
                    var activeList = await _db.Database
                        .SqlQueryRaw<int>("SELECT COUNT(*)::int AS \"Value\" FROM pg_stat_activity WHERE datname = current_database()")
                        .ToListAsync(cancellationToken);
                    if (activeList.Count > 0)
                        dbActiveConnections = activeList[0];

                    var maxList = await _db.Database
                        .SqlQueryRaw<int>("SELECT current_setting('max_connections')::int AS \"Value\"")
                        .ToListAsync(cancellationToken);
                    if (maxList.Count > 0)
                        dbMaxConnections = maxList[0];
                }
                catch { /* bỏ qua nếu không có quyền đọc pg_stat_activity */ }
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

        var (latencyLevel, latencyLabel) = !dbHealthy
            ? ("error", "Mất kết nối")
            : dbLatencyMs < 15
                ? ("fast", "Rất nhanh")
                : dbLatencyMs <= 60
                    ? ("normal", "Bình thường")
                    : ("slow", "Phản hồi chậm");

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
            .Take(100)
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

        var formattedIssues = recentOutboxIssues.Select(m =>
        {
            var shortName = ExtractShortEventName(m.EventType);
            return new
            {
                m.Id,
                eventName = shortName,
                displayName = TranslateEventName(shortName),
                m.Status,
                statusLabel = m.Status == "DeadLetter" ? "Đã dừng gửi (lỗi nhiều lần)" : "Đang chờ thử lại",
                m.RetryCount,
                occurredAtVn = m.OccurredOn.Add(VietnamTime.Offset).ToString("dd/MM/yyyy HH:mm:ss"),
                nextRetryAtVn = m.NextRetryAt.HasValue
                    ? m.NextRetryAt.Value.Add(VietnamTime.Offset).ToString("dd/MM/yyyy HH:mm:ss")
                    : null,
                error = SummarizeError(m.Error)
            };
        }).ToList();

        // 3. Active User Sessions & SignalR Online Users
        var onlineUsersCount = _connectionTracker.GetOnlineUsers().Count;
        var activeSessionsCount = 0;
        try
        {
            activeSessionsCount = await _db.UserSessions
                .AsNoTracking()
                .CountAsync(s => !s.IsRevoked && s.ExpiredAt > nowUtc, cancellationToken);
        }
        catch { activeSessionsCount = 0; }

        // 4. Process RAM, CPU count & Host Disk Space
        using var process = Process.GetCurrentProcess();
        var startedAtUtc = process.StartTime.ToUniversalTime();
        var uptimeSeconds = Math.Max(0, (long)(nowUtc - startedAtUtc).TotalSeconds);
        var workingSetMb = Math.Round(process.WorkingSet64 / (1024d * 1024d), 1);
        var gcHeapMb = Math.Round(GC.GetTotalMemory(forceFullCollection: false) / (1024d * 1024d), 1);

        var gcInfo = GC.GetGCMemoryInfo();
        var totalMemoryMb = gcInfo.TotalAvailableMemoryBytes > 0
            ? Math.Round(gcInfo.TotalAvailableMemoryBytes / (1024d * 1024d), 0)
            : 0;
        var memoryUsagePercent = totalMemoryMb > 0
            ? Math.Min(100, Math.Round((workingSetMb * 100d) / totalMemoryMb, 1))
            : 0;

        var logsDir = ResolveLogsDirectory();
        var (diskTotalGb, diskUsedGb, diskFreeGb, diskUsagePercent) = ReadDiskMetrics(logsDir);

        // 5. Latest Backup Status & Today's App Logs (từ volume /app/logs)
        var backupInfo = ReadLatestBackupStatus(logsDir);
        var logSummary = ReadTodayAppLogs(logsDir, nowVn);

        // 6. Integration Statuses (booleans only — never expose secrets/tokens)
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

        // 7. Human-readable Vietnamese Health Evaluation & Alerts
        var alerts = new List<string>();
        if (!dbHealthy)
            alerts.Add("Cơ sở dữ liệu PostgreSQL đang mất kết nối.");
        else if (dbLatencyMs > 60)
            alerts.Add($"Cơ sở dữ liệu phản hồi chậm ({dbLatencyMs} ms).");

        if (deadLetterCount > 0)
            alerts.Add($"Có {deadLetterCount} email/tác vụ nền bị dừng do gửi thất bại nhiều lần.");
        if (failedCount > 0)
            alerts.Add($"Có {failedCount} email/tác vụ nền đang chờ thử lại sau lỗi.");

        if (memoryUsagePercent >= 85)
            alerts.Add($"Bộ nhớ RAM ứng dụng đang ở mức cao ({memoryUsagePercent}%).");

        if (diskTotalGb > 0 && (diskUsagePercent >= 85 || diskFreeGb < 1.5))
            alerts.Add($"Dung lượng ổ đĩa máy chủ sắp đầy (còn trống {diskFreeGb} GB / {diskTotalGb} GB).");

        if (backupInfo.HasBackupLog && string.Equals(backupInfo.LastStatus, "Failed", StringComparison.OrdinalIgnoreCase))
            alerts.Add("Bản sao lưu dữ liệu tự động gần nhất bị thất bại.");

        if (logSummary.ErrorCountToday >= 10)
            alerts.Add($"Hôm nay đã ghi nhận {logSummary.ErrorCountToday} lỗi kỹ thuật trong nhật ký máy chủ.");

        var overallStatus = !dbHealthy
            ? "Unhealthy"
            : alerts.Count > 0
                ? "Degraded"
                : "Healthy";

        var statusTitle = overallStatus switch
        {
            "Unhealthy" => "Hệ thống đang gặp sự cố nghiêm trọng",
            "Degraded" => "Hệ thống vẫn hoạt động nhưng có mục cần kiểm tra",
            _ => "Hệ thống đang vận hành ổn định"
        };

        var statusSummary = overallStatus switch
        {
            "Healthy" => "Cơ sở dữ liệu, bộ nhớ, ổ đĩa và hàng đợi gửi email đều nằm trong ngưỡng an toàn.",
            _ => string.Join(" ", alerts)
        };

        return Ok(new
        {
            isSuccess = true,
            statusCode = StatusCodes.Status200OK,
            message = "Lấy thông tin giám sát hệ thống thành công",
            traceId = HttpContext.TraceIdentifier,
            data = new
            {
                overallStatus,
                statusTitle,
                statusSummary,
                alerts,
                checkedAtUtc = nowUtc,
                checkedAtVn = nowVn.ToString("dd/MM/yyyy HH:mm:ss"),
                runtime = new
                {
                    environment = _environment.EnvironmentName,
                    appVersion = _configuration["APP_VERSION"] ?? "local",
                    dotNetVersion = Environment.Version.ToString(),
                    processorCount = Environment.ProcessorCount,
                    workingSetMb,
                    gcHeapMb,
                    totalMemoryMb,
                    memoryUsagePercent,
                    uptimeSeconds,
                    startedAtVn = startedAtUtc.Add(VietnamTime.Offset).ToString("dd/MM/yyyy HH:mm:ss")
                },
                disk = new
                {
                    totalGb = diskTotalGb,
                    usedGb = diskUsedGb,
                    freeGb = diskFreeGb,
                    usagePercent = diskUsagePercent
                },
                database = new
                {
                    healthy = dbHealthy,
                    latencyMs = dbLatencyMs,
                    latencyLevel,
                    latencyLabel,
                    sizeMb = dbSizeMb,
                    activeConnections = dbActiveConnections,
                    maxConnections = dbMaxConnections
                },
                realtime = new
                {
                    onlineUsersCount,
                    activeSessionsCount
                },
                backup = new
                {
                    hasBackupLog = backupInfo.HasBackupLog,
                    lastStatus = backupInfo.LastStatus,
                    lastStatusLabel = backupInfo.LastStatusLabel,
                    lastRunAtVn = backupInfo.LastRunAtVn,
                    lastFileSize = backupInfo.LastFileSize,
                    cloudStatus = backupInfo.CloudStatus,
                    summaryLine = backupInfo.SummaryLine
                },
                logs = new
                {
                    errorCountToday = logSummary.ErrorCountToday,
                    warningCountToday = logSummary.WarningCountToday,
                    recentErrors = logSummary.RecentErrors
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

    private string ResolveLogsDirectory()
    {
        var contentLogs = Path.Combine(_environment.ContentRootPath ?? AppContext.BaseDirectory, "logs");
        if (Directory.Exists(contentLogs))
            return contentLogs;

        if (Directory.Exists("/app/logs"))
            return "/app/logs";

        return AppContext.BaseDirectory;
    }

    private static (double TotalGb, double UsedGb, double FreeGb, double UsagePercent) ReadDiskMetrics(string path)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            if (string.IsNullOrWhiteSpace(root))
                return (0, 0, 0, 0);

            var drive = new DriveInfo(root);
            if (!drive.IsReady || drive.TotalSize <= 0)
                return (0, 0, 0, 0);

            var totalGb = Math.Round(drive.TotalSize / (1024d * 1024d * 1024d), 1);
            var freeGb = Math.Round(drive.AvailableFreeSpace / (1024d * 1024d * 1024d), 1);
            var usedGb = Math.Max(0, Math.Round(totalGb - freeGb, 1));
            var pct = Math.Min(100, Math.Round((usedGb * 100d) / totalGb, 1));
            return (totalGb, usedGb, freeGb, pct);
        }
        catch
        {
            return (0, 0, 0, 0);
        }
    }

    private sealed record BackupStatusSnapshot(
        bool HasBackupLog,
        string LastStatus,
        string LastStatusLabel,
        string? LastRunAtVn,
        string? LastFileSize,
        string? CloudStatus,
        string? SummaryLine);

    private static BackupStatusSnapshot ReadLatestBackupStatus(string logsDir)
    {
        var backupLogPath = Path.Combine(logsDir, "backup.log");
        if (!System.IO.File.Exists(backupLogPath))
        {
            return new BackupStatusSnapshot(
                false,
                "Unknown",
                "Chưa có lịch sử sao lưu",
                null,
                null,
                null,
                "Chưa ghi nhận lượt chạy backup-production.sh nào trong thư mục logs.");
        }

        try
        {
            var lines = ReadTailLines(backupLogPath, maxBytes: 32 * 1024);
            string? lastRunAt = null;
            string? lastFileSize = null;
            string? cloudStatus = null;
            string? summaryLine = null;
            string lastStatus = "Unknown";
            string lastStatusLabel = "Chưa rõ trạng thái";

            for (var i = lines.Count - 1; i >= 0; i--)
            {
                var line = lines[i];
                if (lastFileSize is null && line.Contains("Dump & kiểm chứng thành công:", StringComparison.Ordinal))
                {
                    var parenStart = line.LastIndexOf('(');
                    var parenEnd = line.LastIndexOf(')');
                    if (parenStart > 0 && parenEnd > parenStart)
                    {
                        lastFileSize = line[(parenStart + 1)..parenEnd];
                    }
                }

                if (lastStatus == "Unknown" && line.Contains("[ERROR]", StringComparison.Ordinal))
                {
                    lastStatus = "Failed";
                    lastStatusLabel = "Sao lưu gần nhất thất bại";
                    lastRunAt = ExtractBackupTimestamp(line);
                    summaryLine = line;
                }
                else if (lastStatus == "Unknown" && line.Contains("Hoàn tất backup.", StringComparison.Ordinal))
                {
                    lastStatus = "Success";
                    lastStatusLabel = "Sao lưu gần nhất thành công";
                    lastRunAt = ExtractBackupTimestamp(line);
                    summaryLine = line;
                    var idx = line.IndexOf("Hoàn tất backup.", StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        cloudStatus = line[(idx + "Hoàn tất backup.".Length)..].Trim();
                    }
                }

                if (lastStatus != "Unknown" && lastFileSize is not null)
                    break;
            }

            return new BackupStatusSnapshot(
                true,
                lastStatus,
                lastStatusLabel,
                lastRunAt,
                lastFileSize,
                cloudStatus,
                summaryLine);
        }
        catch
        {
            return new BackupStatusSnapshot(false, "Unknown", "Không đọc được backup.log", null, null, null, null);
        }
    }

    private static string? ExtractBackupTimestamp(string line)
    {
        if (line.Length < 19) return null;
        return line[..19];
    }

    private sealed record AppErrorEntry(string TimestampVn, string TraceId, string Message);
    private sealed record AppLogSummary(int ErrorCountToday, int WarningCountToday, List<AppErrorEntry> RecentErrors);

    private static AppLogSummary ReadTodayAppLogs(string logsDir, DateTime nowVn)
    {
        var fileName = $"etm-{nowVn:yyyyMMdd}.log";
        var logPath = Path.Combine(logsDir, fileName);
        if (!System.IO.File.Exists(logPath))
            return new AppLogSummary(0, 0, new List<AppErrorEntry>());

        try
        {
            var lines = ReadTailLines(logPath, maxBytes: 512 * 1024);
            var errCount = 0;
            var wrnCount = 0;
            var recentErrors = new List<AppErrorEntry>();

            foreach (var line in lines)
            {
                var match = LogLineRegex.Match(line);
                if (!match.Success)
                    continue;

                var level = match.Groups["lvl"].Value;
                if (level == "WRN")
                {
                    wrnCount++;
                }
                else if (level == "ERR" || level == "FTL")
                {
                    errCount++;
                    var ts = match.Groups["ts"].Value;
                    var trace = match.Groups["trace"].Value;
                    var msg = SummarizeError(match.Groups["msg"].Value) ?? "Lỗi hệ thống";
                    recentErrors.Add(new AppErrorEntry(
                        ts.Length >= 19 ? ts[..19] : ts,
                        string.IsNullOrWhiteSpace(trace) ? "—" : trace,
                        msg));
                }
            }

            recentErrors.Reverse();
            return new AppLogSummary(errCount, wrnCount, recentErrors.Take(100).ToList());
        }
        catch
        {
            return new AppLogSummary(0, 0, new List<AppErrorEntry>());
        }
    }

    private static List<string> ReadTailLines(string path, int maxBytes)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var start = Math.Max(0, fs.Length - maxBytes);
        fs.Seek(start, SeekOrigin.Begin);
        using var reader = new StreamReader(fs, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        if (start > 0)
            reader.ReadLine(); // bỏ dòng bị cắt nửa ở đầu buffer

        var result = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            result.Add(line);
        }
        return result;
    }

    private static string ExtractShortEventName(string? eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
            return "UnknownEvent";
        var beforeComma = eventType.Split(',')[0].Trim();
        var lastSep = beforeComma.LastIndexOfAny(['.', '+']);
        return lastSep >= 0 && lastSep < beforeComma.Length - 1
            ? beforeComma[(lastSep + 1)..]
            : beforeComma;
    }

    private static string TranslateEventName(string shortName)
    {
        return shortName switch
        {
            "EmailRegistedIntergrationEvent" => "Gửi email kích hoạt tài khoản",
            "NotificationEmailQueuedIntegrationEvent" => "Gửi email thông báo công việc",
            "EmployeeCreatedIntegrationEvent" => "Gửi email cấp tài khoản nhân viên mới",
            "PasswordResetRequestedIntegrationEvent" => "Gửi email đặt lại mật khẩu",
            _ => shortName
        };
    }

    private static string? SummarizeError(string? rawError)
    {
        if (string.IsNullOrWhiteSpace(rawError))
            return null;

        var firstLine = rawError
            .Replace("\r", " ")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault()?.Trim() ?? rawError.Trim();

        var sanitized = SensitiveTokenRegex.Replace(firstLine, "$1=***");
        return sanitized.Length > 240 ? sanitized[..240] + "…" : sanitized;
    }
}
