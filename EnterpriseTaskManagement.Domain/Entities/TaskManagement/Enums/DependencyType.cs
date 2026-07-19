namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement.Enums;

/// <summary>
/// Loại phụ thuộc giữa hai Task.
/// </summary>
public enum DependencyType
{
    /// <summary>
    /// Task đích chỉ được bắt đầu khi Task nguồn hoàn thành.
    /// </summary>
    FinishToStart = 1,

    /// <summary>
    /// Hai Task phải bắt đầu cùng nhau.
    /// </summary>
    StartToStart = 2,

    /// <summary>
    /// Hai Task phải kết thúc cùng nhau.
    /// </summary>
    FinishToFinish = 3,

    /// <summary>
    /// Task đích chỉ được kết thúc khi Task nguồn bắt đầu.
    /// </summary>
    StartToFinish = 4
}