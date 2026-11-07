namespace EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

/// <summary>
/// Ngữ cảnh truy vấn của người dùng phục vụ phân quyền.
/// </summary>
public sealed record AIQueryContext(
    Guid UserId,
    Guid? EmployeeId,
    Guid? DepartmentId,
    bool IsAdmin);

/// <summary>
/// Kết quả thực thi một tool SQL.
/// </summary>
public sealed record AIToolResult(
    string ToolName,
    bool Success,
    object? Data,
    string? Error);

/// <summary>
/// Service điều phối thực thi các công cụ SQL có sẵn trong hệ thống.
/// </summary>
public interface IAIDataQueryService
{
    Task<AIToolResult> ExecuteToolAsync(
        string toolName,
        Dictionary<string, string> parameters,
        AIQueryContext context,
        CancellationToken cancellationToken = default);

    IReadOnlyList<string> RegisteredTools { get; }
}

