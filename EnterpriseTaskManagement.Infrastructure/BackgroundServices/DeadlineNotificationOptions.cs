namespace EnterpriseTaskManagement.Infrastructure.BackgroundServices;

public sealed class DeadlineNotificationOptions
{
    public bool Enabled { get; set; } = true;

    public int PollingMilliseconds { get; set; } = 60_000;

    public int DueSoonHours { get; set; } = 24;
}
