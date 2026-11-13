
namespace EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

/// <summary>
/// Kế hoạch truy vấn dữ liệu do AI đề xuất.
/// Backend bắt buộc validate và áp dụng Data Scope trước khi thực thi.
/// </summary>
public sealed record AIQueryPlan
{
    /// <summary>
    /// sql, vector, hybrid, clarify, out_of_scope
    /// </summary>
    public string Route { get; init; } = "clarify";

    /// <summary>
    /// Entity cần truy vấn: Project, Task, Employee...
    /// </summary>
    public string? Entity { get; init; }

    /// <summary>
    /// Các phép tổng hợp: count, sum, avg, min, max.
    /// </summary>
    public List<AIQueryMetric> Metrics { get; init; } = [];

    /// <summary>
    /// Các điều kiện lọc.
    /// </summary>
    public List<AIQueryFilter> Filters { get; init; } = [];

    /// <summary>
    /// Các trường nhóm dữ liệu.
    /// </summary>
    public List<string> GroupBy { get; init; } = [];

    /// <summary>
    /// Các trường sắp xếp.
    /// </summary>
    public List<AIQueryOrderBy> OrderBy { get; init; } = [];

    /// <summary>
    /// Số lượng bản ghi tối đa.
    /// </summary>
    public int Limit { get; init; } = 20;

    /// <summary>
    /// Nội dung câu hỏi gốc của người dùng.
    /// </summary>
    public string? UserQuestion { get; init; }

    /// <summary>
    /// Đánh dấu câu hỏi mang tính cá nhân ("công việc của tôi", "task của tôi", "của mình").
    /// </summary>
    public bool IsPersonal { get; init; }
}

/// <summary>
/// Một phép tổng hợp dữ liệu.
/// </summary>
public sealed record AIQueryMetric
{
    public string Function { get; init; } = "count";

    public string? Field { get; init; }

    public string? Alias { get; init; }
}

/// <summary>
/// Điều kiện lọc dữ liệu.
/// </summary>
public sealed record AIQueryFilter
{
    public string Field { get; init; } = string.Empty;

    public string Operator { get; init; } = "equals";

    public object? Value { get; init; }
}

/// <summary>
/// Điều kiện sắp xếp.
/// </summary>
public sealed record AIQueryOrderBy
{
    public string Field { get; init; } = string.Empty;

    public string Direction { get; init; } = "asc";
}
