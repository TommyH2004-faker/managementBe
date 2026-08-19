using EnterpriseTaskManagement.Application.Abstractions.Logging;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.Logging;

/// <summary>
/// Implementation of audit logging for authentication events
/// </summary>
public class AuditLogger : IAuditLogger
{
    private readonly ILogger<AuditLogger> _logger;

    public AuditLogger(ILogger<AuditLogger> logger)
    {
        _logger = logger;
    }
    public async Task LogAsync(string eventType, string message, string ipAddress, Guid? userId)
    {
        try
        {
            var auditEntry = new
            {
                Timestamp = DateTime.UtcNow,
                EventType = eventType,
                Message = message,
                IpAddress = ipAddress,
                UserId = userId
            };

            _logger.LogInformation(
                "[AUDIT] {EventType} | User: {UserId} | IP: {IpAddress} | Message: {Message}",
                eventType,
                userId?.ToString() ?? "N/A",
                ipAddress,
                message);

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging audit event: {EventType}", eventType);
        }
    }
}