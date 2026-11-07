
namespace EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

/// <summary>
/// Một trường dữ liệu được phép truy vấn.
/// </summary>
public sealed record AIQueryField
{
    /// <summary>
    /// Tên trường logic mà AI sử dụng.
    /// Ví dụ: projectName.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Tên cột thực tế trong PostgreSQL.
    /// </summary>
    public string ColumnName { get; init; } = string.Empty;

    /// <summary>
    /// Kiểu dữ liệu: string, number, date, boolean, guid.
    /// </summary>
    public string DataType { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Những phép so sánh được phép sử dụng.
    /// </summary>
    public IReadOnlyList<string> AllowedOperators { get; init; }
        = Array.Empty<string>();

    public bool IsGroupable { get; init; }

    public bool IsSortable { get; init; }

    /// <summary>
    /// Không cho phép AI truy vấn trường nhạy cảm.
    /// </summary>
    public bool IsSensitive { get; init; }
}

/// <summary>
/// Một Entity được phép truy vấn.
/// </summary>
public sealed record AIQueryEntity
{
    /// <summary>
    /// Tên logic: Task, Project, Employee.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Tên bảng PostgreSQL.
    /// </summary>
    public string TableName { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public IReadOnlyList<AIQueryField> Fields { get; init; }
        = Array.Empty<AIQueryField>();
}

/// <summary>
/// Schema tổng thể cung cấp cho Gemini.
/// </summary>
public sealed record AIQuerySchema
{
    public IReadOnlyList<AIQueryEntity> Entities { get; init; }
        = Array.Empty<AIQueryEntity>();
}
