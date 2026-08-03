namespace EnterpriseTaskManagement.Infrastructure.BackgroundServices;

public sealed class OutboxOptions
{
    /// <summary>
    /// Số event đọc từ DB mỗi lần.
    /// </summary>
    public int BatchSize { get; set; } = 500;

    /// <summary>
    /// Số worker xử lý song song.
    /// </summary>
    public int WorkerCount { get; set; } = Environment.ProcessorCount;

    /// <summary>
    /// Kích thước Channel trong RAM.
    /// </summary>
    public int ChannelCapacity { get; set; } = 5000;

    /// <summary>
    /// Thời gian poll DB.
    /// </summary>
    public int PollingMilliseconds { get; set; } = 100;

    /// <summary>
    /// Retry tối đa.
    /// </summary>
    public int MaxRetry { get; set; } = 5;
}