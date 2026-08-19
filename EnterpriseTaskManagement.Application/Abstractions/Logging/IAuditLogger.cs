namespace EnterpriseTaskManagement.Application.Abstractions.Logging;


public interface IAuditLogger
{

    Task LogAsync(string eventType, string message, string ipAddress, Guid? userId);
}