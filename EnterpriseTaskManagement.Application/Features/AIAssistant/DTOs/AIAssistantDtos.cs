namespace EnterpriseTaskManagement.Application.Features.AIAssistant.DTOs;

public sealed record TaskBreakdownDto(
    Guid TaskId,
    Guid? ChecklistId,
    IReadOnlyList<string> Items,
    bool AppliedToChecklist);

public sealed record TaskSummaryDto(
    Guid TaskId,
    int CommentCount,
    string Summary,
    DateTime GeneratedAt);

public sealed record ProjectRiskForecastDto(
    Guid ProjectId,
    string ProjectName,
    string RiskLevel, // "Thấp", "Trung bình", "Cao"
    int RiskScore, // 0 - 100
    int TotalTasks,
    int CompletedTasks,
    int OverdueTasks,
    int BlockedTasks,
    double ProgressPercentage,
    int RemainingDays,
    string Diagnosis,
    IReadOnlyList<string> Recommendations);

public sealed record AIDraftTaskCurrentStateDto(
    string? Title,
    string? Description,
    int? TaskType,
    int? Priority,
    Guid? ColumnId,
    string? StartDate,
    string? DueDate,
    IReadOnlyList<Guid>? AssigneeIds,
    IReadOnlyList<Guid>? LabelIds,
    IReadOnlyList<string>? ChecklistItems);

public sealed record AIDraftTaskResponseDto(
    string Reply,
    string Title,
    string Description,
    int TaskType,
    int Priority,
    Guid? ColumnId,
    string? StartDate,
    string? DueDate,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<string> ChecklistItems);
