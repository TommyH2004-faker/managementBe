
namespace EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

/// <summary>
/// Kết quả thực thi Dynamic SQL.
/// </summary>
public sealed record AIQueryExecutionResult(
    string Entity,
    IReadOnlyList<Dictionary<string, object?>> Rows,
    int RowCount);
