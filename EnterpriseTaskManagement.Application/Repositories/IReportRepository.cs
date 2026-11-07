using EnterpriseTaskManagement.Application.DTOs;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IReportRepository
{
    Task<ReportOverviewDto> GetReportOverviewAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectProgressReportItemDto>> GetProjectProgressReportAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmployeePerformanceReportItemDto>> GetEmployeePerformanceReportAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken = default);

    Task<TasksOverTimeReportDto> GetTasksOverTimeReportAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartmentPerformanceReportItemDto>> GetDepartmentPerformanceReportAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomReportRowDto>> GetCustomReportAsync(
        ReportFilterInput filter,
        string groupBy,
        CancellationToken cancellationToken = default);
}

