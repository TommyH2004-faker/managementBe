namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record ReportFilterInput(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    Guid? DepartmentId = null,
    Guid? ProjectId = null,
    Guid? EmployeeId = null);

public sealed record ReportOptionItemDto(
    Guid Id,
    string Code,
    string Name);

public sealed record ReportProjectOptionDto(
    Guid Id,
    string Code,
    string Name,
    Guid DepartmentId);

public sealed record ReportEmployeeOptionDto(
    Guid Id,
    Guid UserId,
    string EmployeeCode,
    string FullName,
    Guid DepartmentId,
    string DepartmentName);

public sealed record ReportFilterOptionsDto(
    IReadOnlyList<ReportOptionItemDto> Departments,
    IReadOnlyList<ReportProjectOptionDto> Projects,
    IReadOnlyList<ReportEmployeeOptionDto> Employees);

public sealed record ReportKpiSummaryDto(
    int ExportableReportsCount,
    int OnTrackProjects,
    int AtRiskProjects,
    int BehindProjects,
    int TotalProjects,
    int TotalTasks,
    int CompletedTasks,
    int InProgressTasks,
    int OverdueTasks,
    int OverallCompletionRate);

public sealed record TasksOverTimePointDto(
    string Label,
    string PeriodKey,
    int CreatedCount,
    int CompletedCount,
    int OverdueCount);

public sealed record TasksOverTimeReportDto(
    IReadOnlyList<TasksOverTimePointDto> Points,
    string RangeLabel,
    string SourceLabel,
    DateTime GeneratedAt);

public sealed record ProjectProgressReportItemDto(
    Guid ProjectId,
    string ProjectCode,
    string ProjectName,
    Guid DepartmentId,
    string DepartmentName,
    string ManagerName,
    string ProjectStatus,
    int TotalTasks,
    int CompletedTasks,
    int InProgressTasks,
    int OverdueTasks,
    int Progress,
    string HealthStatus,
    string StatusColor,
    DateTime StartDate,
    DateTime? EndDate);

public sealed record EmployeePerformanceReportItemDto(
    Guid EmployeeId,
    Guid UserId,
    string EmployeeCode,
    string FullName,
    Guid DepartmentId,
    string DepartmentName,
    int TotalAssignedTasks,
    int CompletedTasks,
    int InProgressTasks,
    int OverdueTasks,
    int CompletionRate,
    string Evaluation,
    string BadgeColor);

public sealed record DepartmentPerformanceReportItemDto(
    Guid DepartmentId,
    string DepartmentCode,
    string DepartmentName,
    int ActiveEmployeesCount,
    int TotalProjects,
    int TotalTasks,
    int CompletedTasks,
    int InProgressTasks,
    int OverdueTasks,
    int CompletionRate,
    string BadgeColor);

public sealed record CustomReportRowDto(
    string Key,
    string Name,
    string Subtitle,
    int TotalTasks,
    int CompletedTasks,
    int InProgressTasks,
    int OverdueTasks,
    int CompletionRate,
    string StatusLabel,
    string StatusColor);

public sealed record ReportOverviewDto(
    ReportKpiSummaryDto KpiSummary,
    TasksOverTimeReportDto TasksOverTime,
    IReadOnlyList<ProjectProgressReportItemDto> ProjectProgress,
    IReadOnlyList<EmployeePerformanceReportItemDto> EmployeePerformance,
    IReadOnlyList<DepartmentPerformanceReportItemDto> DepartmentPerformance,
    ReportFilterOptionsDto FilterOptions,
    DateTime GeneratedAt,
    string ScopeType = "company",
    string ScopeLabel = "Toàn công ty",
    bool CanViewDepartmentSummary = true);

public sealed record ReportExportFileDto(
    byte[] Content,
    string ContentType,
    string FileName);

