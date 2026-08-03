namespace EnterpriseTaskManagement.Application.Common.Settings;

public sealed class EmailSettings
{
    public string Host { get; init; } = string.Empty;

    public int Port { get; init; }

    public bool EnableSsl { get; init; }

    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string FromEmail { get; init; } = string.Empty;

    public string FromName { get; init; } = string.Empty;
}