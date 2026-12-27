using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using TaskPriority = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskPriority;
using TaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class ReportRepository : IReportRepository
{
    private readonly ApplicationDbContext _db;
    private readonly IProjectAccessService _projectAccess;
    private readonly ICurrentUser? _currentUser;

    public ReportRepository(
        ApplicationDbContext db,
        IProjectAccessService projectAccess,
        ICurrentUser? currentUser = null)
    {
        _db = db;
        _projectAccess = projectAccess;
        _currentUser = currentUser;
    }

    public async Task<ReportOverviewDto> GetReportOverviewAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(filter, cancellationToken);
        var now = DateTime.UtcNow;

        var projectProgress = BuildProjectProgress(snapshot, now);
        var employeePerformance = BuildEmployeePerformance(snapshot, now);
        var departmentPerformance = BuildDepartmentPerformance(snapshot, now);
        var tasksOverTime = BuildTasksOverTime(snapshot, filter, now);

        var totalTasks = snapshot.FilteredTasks.Count;
        var completedTasks = snapshot.FilteredTasks.Count(t => t.Status == TaskStatus.Done);
        var inProgressTasks = snapshot.FilteredTasks.Count(t =>
            t.Status == TaskStatus.InProgress || t.Status == TaskStatus.Review);
        var today = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc(now);
        var overdueTasks = snapshot.FilteredTasks.Count(t =>
            t.DueDate.HasValue &&
            t.DueDate.Value < today &&
            t.Status != TaskStatus.Done);

        var overallCompletionRate = totalTasks > 0
            ? (int)Math.Round(completedTasks * 100.0 / totalTasks)
            : 0;

        var kpiSummary = new ReportKpiSummaryDto(
            ExportableReportsCount: 4,
            OnTrackProjects: projectProgress.Count(p => p.HealthStatus == "On track"),
            AtRiskProjects: projectProgress.Count(p => p.HealthStatus == "At risk"),
            BehindProjects: projectProgress.Count(p => p.HealthStatus == "Behind"),
            TotalProjects: projectProgress.Count,
            TotalTasks: totalTasks,
            CompletedTasks: completedTasks,
            InProgressTasks: inProgressTasks,
            OverdueTasks: overdueTasks,
            OverallCompletionRate: overallCompletionRate);

        return new ReportOverviewDto(
            KpiSummary: kpiSummary,
            TasksOverTime: tasksOverTime,
            ProjectProgress: projectProgress,
            EmployeePerformance: employeePerformance,
            DepartmentPerformance: departmentPerformance,
            FilterOptions: snapshot.FilterOptions,
            GeneratedAt: now,
            ScopeType: snapshot.ScopeType,
            ScopeLabel: snapshot.ScopeLabel,
            CanViewDepartmentSummary: snapshot.CanViewDepartmentSummary);
    }

    public async Task<IReadOnlyList<ProjectProgressReportItemDto>> GetProjectProgressReportAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(filter, cancellationToken);
        return BuildProjectProgress(snapshot, DateTime.UtcNow);
    }

    public async Task<IReadOnlyList<EmployeePerformanceReportItemDto>> GetEmployeePerformanceReportAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(filter, cancellationToken);
        return BuildEmployeePerformance(snapshot, DateTime.UtcNow);
    }

    public async Task<TasksOverTimeReportDto> GetTasksOverTimeReportAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(filter, cancellationToken);
        return BuildTasksOverTime(snapshot, filter, DateTime.UtcNow);
    }

    public async Task<IReadOnlyList<DepartmentPerformanceReportItemDto>> GetDepartmentPerformanceReportAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(filter, cancellationToken);
        return BuildDepartmentPerformance(snapshot, DateTime.UtcNow);
    }

    public async Task<IReadOnlyList<CustomReportRowDto>> GetCustomReportAsync(
        ReportFilterInput filter,
        string groupBy,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(filter, cancellationToken);
        var now = DateTime.UtcNow;
        var today = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc(now);
        var mode = (groupBy ?? "project").Trim().ToLowerInvariant();

        switch (mode)
        {
            case "department":
            {
                var depts = BuildDepartmentPerformance(snapshot, now);
                return depts.Select(d => new CustomReportRowDto(
                    Key: d.DepartmentId.ToString(),
                    Name: d.DepartmentName,
                    Subtitle: $"{d.DepartmentCode} · {d.ActiveEmployeesCount} nhân sự · {d.TotalProjects} dự án",
                    TotalTasks: d.TotalTasks,
                    CompletedTasks: d.CompletedTasks,
                    InProgressTasks: d.InProgressTasks,
                    OverdueTasks: d.OverdueTasks,
                    CompletionRate: d.CompletionRate,
                    StatusLabel: d.CompletionRate >= 80 ? "Hiệu quả cao" : (d.CompletionRate >= 50 ? "Ổn định" : "Cần cải thiện"),
                    StatusColor: d.BadgeColor)).ToList();
            }

            case "employee":
            {
                var emps = BuildEmployeePerformance(snapshot, now);
                return emps.Select(e => new CustomReportRowDto(
                    Key: e.EmployeeId.ToString(),
                    Name: e.FullName,
                    Subtitle: $"{e.EmployeeCode} · {e.DepartmentName}",
                    TotalTasks: e.TotalAssignedTasks,
                    CompletedTasks: e.CompletedTasks,
                    InProgressTasks: e.InProgressTasks,
                    OverdueTasks: e.OverdueTasks,
                    CompletionRate: e.CompletionRate,
                    StatusLabel: e.Evaluation,
                    StatusColor: e.BadgeColor)).ToList();
            }

            case "priority":
            {
                var priorities = new[]
                {
                    (Priority: TaskPriority.High, Label: "Ưu tiên Cao (High)", Color: "danger"),
                    (Priority: TaskPriority.Medium, Label: "Ưu tiên Trung bình (Medium)", Color: "warning"),
                    (Priority: TaskPriority.Low, Label: "Ưu tiên Thấp (Low)", Color: "info"),
                };

                return priorities.Select(item =>
                {
                    var tasks = snapshot.FilteredTasks.Where(t => t.Priority == item.Priority).ToList();
                    var total = tasks.Count;
                    var done = tasks.Count(t => t.Status == TaskStatus.Done);
                    var inProg = tasks.Count(t => t.Status == TaskStatus.InProgress || t.Status == TaskStatus.Review);
                    var overdue = tasks.Count(t => t.DueDate.HasValue && t.DueDate.Value < today && t.Status != TaskStatus.Done);
                    var rate = total > 0 ? (int)Math.Round(done * 100.0 / total) : 0;

                    return new CustomReportRowDto(
                        Key: item.Priority.ToString(),
                        Name: item.Label,
                        Subtitle: $"Mức độ ưu tiên {item.Priority}",
                        TotalTasks: total,
                        CompletedTasks: done,
                        InProgressTasks: inProg,
                        OverdueTasks: overdue,
                        CompletionRate: rate,
                        StatusLabel: $"{rate}% hoàn thành",
                        StatusColor: item.Color);
                }).ToList();
            }

            case "status":
            {
                var statuses = new[]
                {
                    (Status: TaskStatus.Todo, Label: "Chờ thực hiện (Todo)", Color: "secondary"),
                    (Status: TaskStatus.InProgress, Label: "Đang thực hiện (In Progress)", Color: "info"),
                    (Status: TaskStatus.Review, Label: "Đang kiểm duyệt (Review)", Color: "warning"),
                    (Status: TaskStatus.Done, Label: "Đã hoàn thành (Done)", Color: "success"),
                };

                var grandTotal = snapshot.FilteredTasks.Count;
                return statuses.Select(item =>
                {
                    var tasks = snapshot.FilteredTasks.Where(t => t.Status == item.Status).ToList();
                    var count = tasks.Count;
                    var overdue = tasks.Count(t => t.DueDate.HasValue && t.DueDate.Value < today && t.Status != TaskStatus.Done);
                    var share = grandTotal > 0 ? (int)Math.Round(count * 100.0 / grandTotal) : 0;

                    return new CustomReportRowDto(
                        Key: item.Status.ToString(),
                        Name: item.Label,
                        Subtitle: $"Chiếm {share}% tổng số công việc",
                        TotalTasks: count,
                        CompletedTasks: item.Status == TaskStatus.Done ? count : 0,
                        InProgressTasks: (item.Status == TaskStatus.InProgress || item.Status == TaskStatus.Review) ? count : 0,
                        OverdueTasks: overdue,
                        CompletionRate: share,
                        StatusLabel: item.Status.ToString(),
                        StatusColor: item.Color);
                }).ToList();
            }

            default:
            {
                var projects = BuildProjectProgress(snapshot, now);
                return projects.Select(p => new CustomReportRowDto(
                    Key: p.ProjectId.ToString(),
                    Name: p.ProjectName,
                    Subtitle: $"{p.ProjectCode} · {p.DepartmentName} · QL: {p.ManagerName}",
                    TotalTasks: p.TotalTasks,
                    CompletedTasks: p.CompletedTasks,
                    InProgressTasks: p.InProgressTasks,
                    OverdueTasks: p.OverdueTasks,
                    CompletionRate: p.Progress,
                    StatusLabel: p.HealthStatus,
                    StatusColor: p.StatusColor)).ToList();
            }
        }
    }

    // =========================================================================
    // INTERNAL SNAPSHOT & BUILDERS
    // =========================================================================

    private sealed record DepartmentRow(Guid Id, string Code, string Name);

    private sealed record EmployeeRow(
        Guid Id,
        Guid UserId,
        string EmployeeCode,
        string FullName,
        Guid DepartmentId);

    private sealed record ProjectRow(
        Guid Id,
        string Code,
        string Name,
        Guid DepartmentId,
        Guid ManagerId,
        ProjectStatus Status,
        DateTime StartDate,
        DateTime? EndDate);

    private sealed record TaskRow(
        Guid Id,
        Guid ProjectId,
        TaskStatus Status,
        TaskPriority Priority,
        int Progress,
        DateTime CreatedAt,
        DateTime? DueDate,
        DateTime? CompletedDate);

    private sealed record AssignmentRow(
        Guid TaskId,
        Guid EmployeeId);

    private sealed record ReportSnapshot(
        List<DepartmentRow> AllDepartments,
        List<EmployeeRow> AllEmployees,
        List<ProjectRow> ScopedProjects,
        List<ProjectRow> FilteredProjects,
        List<EmployeeRow> FilteredEmployees,
        List<DepartmentRow> FilteredDepartments,
        List<TaskRow> AllScopedTasks,
        List<TaskRow> FilteredTasks,
        List<AssignmentRow> ActiveAssignments,
        ReportFilterOptionsDto FilterOptions,
        string ScopeType,
        string ScopeLabel,
        bool CanViewDepartmentSummary);

    private async Task<ReportSnapshot> LoadSnapshotAsync(
        ReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var departments = await _db.Departments
            .AsNoTracking()
            .Where(d => d.IsActive && !d.IsDeleted)
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentRow(d.Id, d.Code, d.Name))
            .ToListAsync(cancellationToken);

        var deptNameById = departments.ToDictionary(d => d.Id, d => d.Name);

        var employees = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && !e.IsDeleted)
            .OrderBy(e => e.FullName)
            .Select(e => new EmployeeRow(
                e.Id,
                e.UserId,
                e.EmployeeCode,
                e.FullName,
                e.DepartmentId))
            .ToListAsync(cancellationToken);

        var scopedProjects = await _projectAccess
            .ApplyScope(_db.Projects)
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ProjectRow(
                p.Id,
                p.Code,
                p.Name,
                p.DepartmentId,
                p.ManagerId,
                p.Status,
                p.StartDate,
                p.EndDate))
            .ToListAsync(cancellationToken);

        var scopeType = "company";
        var scopeLabel = "Toàn công ty";
        var canViewDepartmentSummary = true;

        if (_currentUser is not null && !_currentUser.IsAdmin)
        {
            var actorUserId = _currentUser.UserId;
            var actorEmployeeId = _currentUser.EmployeeId;
            var actorKeys = new HashSet<Guid>();
            if (actorUserId.HasValue && actorUserId.Value != Guid.Empty)
                actorKeys.Add(actorUserId.Value);
            if (actorEmployeeId.HasValue && actorEmployeeId.Value != Guid.Empty)
                actorKeys.Add(actorEmployeeId.Value);

            if (actorUserId.HasValue && actorUserId.Value != Guid.Empty)
            {
                var actorProfileId = employees
                    .FirstOrDefault(e => e.UserId == actorUserId.Value)
                    ?.Id;
                if (actorProfileId.HasValue && actorProfileId.Value != Guid.Empty)
                    actorKeys.Add(actorProfileId.Value);

                var managedDeptIdsByMgr = await _db.Departments
                    .AsNoTracking()
                    .Where(d => d.IsActive && !d.IsDeleted && d.ManagerUserId.HasValue && actorKeys.Contains(d.ManagerUserId.Value))
                    .Select(d => d.Id)
                    .ToListAsync(cancellationToken);

                var managedDeptIdsByRole = await _db.DepartmentMembers
                    .AsNoTracking()
                    .Where(dm =>
                        dm.IsActive &&
                        dm.UserId == actorUserId.Value &&
                        (dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head ||
                         dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.DeputyHead))
                    .Select(dm => dm.DepartmentId)
                    .ToListAsync(cancellationToken);

                var managedDeptIds = managedDeptIdsByMgr
                    .Concat(managedDeptIdsByRole)
                    .ToHashSet();

                if (managedDeptIds.Count > 0)
                {
                    scopeType = "department";
                    scopeLabel = "Phòng ban bạn quản lý";
                    canViewDepartmentSummary = true;

                    // Bảo đảm cả Phó phòng cũng thấy đầy đủ các dự án thuộc phòng ban mình quản lý
                    var deptProjects = await _db.Projects
                        .AsNoTracking()
                        .Where(p => !p.IsDeleted && managedDeptIds.Contains(p.DepartmentId))
                        .OrderByDescending(p => p.CreatedAt)
                        .Select(p => new ProjectRow(
                            p.Id,
                            p.Code,
                            p.Name,
                            p.DepartmentId,
                            p.ManagerId,
                            p.Status,
                            p.StartDate,
                            p.EndDate))
                        .ToListAsync(cancellationToken);

                    var mergedById = scopedProjects.ToDictionary(p => p.Id);
                    foreach (var dp in deptProjects)
                    {
                        mergedById.TryAdd(dp.Id, dp);
                    }

                    scopedProjects = mergedById.Values
                        .Where(p =>
                            managedDeptIds.Contains(p.DepartmentId) ||
                            actorKeys.Contains(p.ManagerId))
                        .ToList();
                }
                else
                {
                    scopeType = "project";
                    scopeLabel = "Dự án bạn phụ trách";
                    canViewDepartmentSummary = false;

                    var pmProjectIds = await _db.ProjectMembers
                        .AsNoTracking()
                        .Where(pm =>
                            pm.IsActive &&
                            pm.Role == ProjectMemberRole.ProjectManager &&
                            actorKeys.Contains(pm.EmployeeId))
                        .Select(pm => pm.ProjectId)
                        .ToListAsync(cancellationToken);

                    var pmProjectSet = pmProjectIds.ToHashSet();

                    // PM thuần chỉ xem báo cáo các dự án mình trực tiếp làm PM, không lộ KPI nhân sự của dự án chỉ tham gia với vai trò Member
                    var strictlyManaged = scopedProjects
                        .Where(p => actorKeys.Contains(p.ManagerId) || pmProjectSet.Contains(p.Id))
                        .ToList();

                    if (strictlyManaged.Count > 0 || pmProjectSet.Count > 0)
                    {
                        scopedProjects = strictlyManaged;
                    }
                }
            }
        }

        var scopedProjectIds = scopedProjects.Select(p => p.Id).ToList();

        var allScopedTasks = await _db.TaskItems
            .AsNoTracking()
            .Where(t =>
                scopedProjectIds.Contains(t.ProjectId) &&
                !t.IsDeleted &&
                !t.IsArchived)
            .Select(t => new TaskRow(
                t.Id,
                t.ProjectId,
                t.Status,
                t.Priority,
                t.Progress,
                t.CreatedAt,
                t.DueDate,
                t.CompletedDate))
            .ToListAsync(cancellationToken);

        var scopedTaskIds = allScopedTasks.Select(t => t.Id).ToList();

        var assignments = await _db.TaskAssignments
            .AsNoTracking()
            .Where(a => a.IsActive && scopedTaskIds.Contains(a.TaskId))
            .Select(a => new AssignmentRow(a.TaskId, a.EmployeeId))
            .ToListAsync(cancellationToken);

        // Không phải Admin: giới hạn danh sách Phòng ban & Nhân sự đúng theo phạm vi các dự án được phép xem
        if (_currentUser is not null && !_currentUser.IsAdmin)
        {
            var scopedDeptIds = scopedProjects.Select(p => p.DepartmentId).ToHashSet();
            departments = departments.Where(d => scopedDeptIds.Contains(d.Id)).ToList();

            var scopedMemberIds = await _db.ProjectMembers
                .AsNoTracking()
                .Where(pm => pm.IsActive && scopedProjectIds.Contains(pm.ProjectId))
                .Select(pm => pm.EmployeeId)
                .ToListAsync(cancellationToken);

            var participantKeys = new HashSet<Guid>(scopedMemberIds.Where(id => id != Guid.Empty));
            foreach (var p in scopedProjects)
            {
                if (p.ManagerId != Guid.Empty) participantKeys.Add(p.ManagerId);
            }

            // Dropdown bộ lọc nhân viên chỉ liệt kê các thành viên đang hoạt động trong dự án (dữ liệu bảng lịch sử vẫn giữ tên người đã rời)
            employees = employees
                .Where(e => participantKeys.Contains(e.Id) || participantKeys.Contains(e.UserId))
                .ToList();
        }

        // Build Filter Options (for dropdowns)
        var filterOptions = new ReportFilterOptionsDto(
            Departments: departments
                .Select(d => new ReportOptionItemDto(d.Id, d.Code, d.Name))
                .ToList(),
            Projects: scopedProjects
                .Select(p => new ReportProjectOptionDto(p.Id, p.Code, p.Name, p.DepartmentId))
                .ToList(),
            Employees: employees
                .Select(e => new ReportEmployeeOptionDto(
                    e.Id,
                    e.UserId,
                    e.EmployeeCode,
                    e.FullName,
                    e.DepartmentId,
                    deptNameById.GetValueOrDefault(e.DepartmentId, "Chưa phân phòng ban")))
                .ToList());

        // Apply filters
        var filteredDepartments = departments;
        if (filter.DepartmentId.HasValue && filter.DepartmentId.Value != Guid.Empty)
        {
            filteredDepartments = departments
                .Where(d => d.Id == filter.DepartmentId.Value)
                .ToList();
        }

        var filteredProjects = scopedProjects;
        if (filter.DepartmentId.HasValue && filter.DepartmentId.Value != Guid.Empty)
        {
            filteredProjects = filteredProjects
                .Where(p => p.DepartmentId == filter.DepartmentId.Value)
                .ToList();
        }
        if (filter.ProjectId.HasValue && filter.ProjectId.Value != Guid.Empty)
        {
            filteredProjects = filteredProjects
                .Where(p => p.Id == filter.ProjectId.Value)
                .ToList();
        }

        var filteredEmployees = employees;
        if (filter.DepartmentId.HasValue && filter.DepartmentId.Value != Guid.Empty)
        {
            filteredEmployees = filteredEmployees
                .Where(e => e.DepartmentId == filter.DepartmentId.Value)
                .ToList();
        }
        if (filter.EmployeeId.HasValue && filter.EmployeeId.Value != Guid.Empty)
        {
            var empFilterId = filter.EmployeeId.Value;
            filteredEmployees = filteredEmployees
                .Where(e => e.Id == empFilterId || e.UserId == empFilterId)
                .ToList();
        }

        // Determine matching Employee keys (Id + UserId) if EmployeeId filter is active
        HashSet<Guid>? employeeMatchIds = null;
        if (filter.EmployeeId.HasValue && filter.EmployeeId.Value != Guid.Empty)
        {
            employeeMatchIds = new HashSet<Guid> { filter.EmployeeId.Value };
            foreach (var emp in employees.Where(e => e.Id == filter.EmployeeId.Value || e.UserId == filter.EmployeeId.Value))
            {
                employeeMatchIds.Add(emp.Id);
                employeeMatchIds.Add(emp.UserId);
            }
        }

        HashSet<Guid>? taskIdsForEmployee = null;
        if (employeeMatchIds is not null)
        {
            taskIdsForEmployee = assignments
                .Where(a => employeeMatchIds.Contains(a.EmployeeId))
                .Select(a => a.TaskId)
                .ToHashSet();

            // Also narrow projects to projects that have tasks assigned to this employee or managed by this employee
            var projectIdsWithEmpTasks = allScopedTasks
                .Where(t => taskIdsForEmployee.Contains(t.Id))
                .Select(t => t.ProjectId)
                .ToHashSet();

            filteredProjects = filteredProjects
                .Where(p => projectIdsWithEmpTasks.Contains(p.Id) || employeeMatchIds.Contains(p.ManagerId))
                .ToList();
        }

        var allowedProjectIds = filteredProjects.Select(p => p.Id).ToHashSet();

        var filteredTasks = allScopedTasks
            .Where(t => allowedProjectIds.Contains(t.ProjectId))
            .ToList();

        if (taskIdsForEmployee is not null)
        {
            filteredTasks = filteredTasks
                .Where(t => taskIdsForEmployee.Contains(t.Id))
                .ToList();
        }

        if (filter.FromDate.HasValue)
        {
            var startUtc = DateTime.SpecifyKind(filter.FromDate.Value.Date, DateTimeKind.Utc);
            filteredTasks = filteredTasks
                .Where(t =>
                    t.CreatedAt >= startUtc ||
                    (t.CompletedDate.HasValue && t.CompletedDate.Value >= startUtc) ||
                    (t.DueDate.HasValue && t.DueDate.Value >= startUtc))
                .ToList();
        }

        if (filter.ToDate.HasValue)
        {
            var endExclusiveUtc = DateTime.SpecifyKind(filter.ToDate.Value.Date.AddDays(1), DateTimeKind.Utc);
            filteredTasks = filteredTasks
                .Where(t =>
                    t.CreatedAt < endExclusiveUtc ||
                    (t.CompletedDate.HasValue && t.CompletedDate.Value < endExclusiveUtc) ||
                    (t.DueDate.HasValue && t.DueDate.Value < endExclusiveUtc))
                .ToList();
        }

        return new ReportSnapshot(
            AllDepartments: departments,
            AllEmployees: employees,
            ScopedProjects: scopedProjects,
            FilteredProjects: filteredProjects,
            FilteredEmployees: filteredEmployees,
            FilteredDepartments: filteredDepartments,
            AllScopedTasks: allScopedTasks,
            FilteredTasks: filteredTasks,
            ActiveAssignments: assignments,
            FilterOptions: filterOptions,
            ScopeType: scopeType,
            ScopeLabel: scopeLabel,
            CanViewDepartmentSummary: canViewDepartmentSummary);
    }

    private static IReadOnlyList<ProjectProgressReportItemDto> BuildProjectProgress(
        ReportSnapshot snapshot,
        DateTime now)
    {
        var today = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc(now);
        var deptLookup = snapshot.AllDepartments.ToDictionary(d => d.Id, d => d.Name);
        var empById = snapshot.AllEmployees.ToDictionary(e => e.Id, e => e.FullName);
        var empByUserId = snapshot.AllEmployees
            .GroupBy(e => e.UserId)
            .ToDictionary(g => g.Key, g => g.First().FullName);

        var tasksByProject = snapshot.FilteredTasks
            .GroupBy(t => t.ProjectId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<ProjectProgressReportItemDto>(snapshot.FilteredProjects.Count);

        foreach (var project in snapshot.FilteredProjects)
        {
            var tasks = tasksByProject.GetValueOrDefault(project.Id) ?? new List<TaskRow>();
            var totalTasks = tasks.Count;
            var completedTasks = tasks.Count(t => t.Status == TaskStatus.Done);
            var inProgressTasks = tasks.Count(t =>
                t.Status == TaskStatus.InProgress || t.Status == TaskStatus.Review);
            var overdueTasks = tasks.Count(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value < today &&
                t.Status != TaskStatus.Done);

            int progress;
            if (totalTasks > 0)
            {
                progress = (int)Math.Round(completedTasks * 100.0 / totalTasks);
                if (completedTasks < totalTasks && progress >= 100)
                    progress = 99;
            }
            else
            {
                progress = project.Status == ProjectStatus.Completed ? 100 : 0;
            }

            // Determine HealthStatus ("On track", "At risk", "Behind") and StatusColor
            string healthStatus;
            string statusColor;

            var isProjectPastEndDate = project.EndDate.HasValue &&
                                       project.EndDate.Value.Date < today &&
                                       project.Status != ProjectStatus.Completed &&
                                       project.Status != ProjectStatus.Cancelled &&
                                       progress < 100;

            var overdueRatio = totalTasks > 0 ? (overdueTasks * 100.0 / totalTasks) : 0;

            if (project.Status == ProjectStatus.Cancelled)
            {
                healthStatus = "Cancelled";
                statusColor = "secondary";
            }
            else if (isProjectPastEndDate || overdueRatio >= 30 || (totalTasks > 0 && progress < 35 && overdueTasks > 0))
            {
                healthStatus = "Behind";
                statusColor = "danger";
            }
            else if (overdueTasks > 0 ||
                     project.Status == ProjectStatus.OnHold ||
                     (project.EndDate.HasValue && project.EndDate.Value.Date <= today.AddDays(7) && progress < 80))
            {
                healthStatus = "At risk";
                statusColor = "warning";
            }
            else
            {
                healthStatus = "On track";
                statusColor = progress >= 50 ? "success" : "info";
            }

            var deptName = deptLookup.GetValueOrDefault(project.DepartmentId, "Chưa phân phòng ban");
            var managerName = empById.GetValueOrDefault(project.ManagerId)
                              ?? empByUserId.GetValueOrDefault(project.ManagerId)
                              ?? "Chưa gán";

            result.Add(new ProjectProgressReportItemDto(
                ProjectId: project.Id,
                ProjectCode: project.Code,
                ProjectName: project.Name,
                DepartmentId: project.DepartmentId,
                DepartmentName: deptName,
                ManagerName: managerName,
                ProjectStatus: project.Status.ToString(),
                TotalTasks: totalTasks,
                CompletedTasks: completedTasks,
                InProgressTasks: inProgressTasks,
                OverdueTasks: overdueTasks,
                Progress: progress,
                HealthStatus: healthStatus,
                StatusColor: statusColor,
                StartDate: project.StartDate,
                EndDate: project.EndDate));
        }

        return result
            .OrderByDescending(p => p.TotalTasks)
            .ThenByDescending(p => p.Progress)
            .ToList();
    }

    private static IReadOnlyList<EmployeePerformanceReportItemDto> BuildEmployeePerformance(
        ReportSnapshot snapshot,
        DateTime now)
    {
        var today = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc(now);
        var deptLookup = snapshot.AllDepartments.ToDictionary(d => d.Id, d => d.Name);
        var filteredTaskMap = snapshot.FilteredTasks.ToDictionary(t => t.Id);

        var result = new List<EmployeePerformanceReportItemDto>();

        foreach (var emp in snapshot.FilteredEmployees)
        {
            var assignedTaskIds = snapshot.ActiveAssignments
                .Where(a => a.EmployeeId == emp.Id || a.EmployeeId == emp.UserId)
                .Select(a => a.TaskId)
                .Distinct()
                .ToList();

            var empTasks = assignedTaskIds
                .Where(id => filteredTaskMap.ContainsKey(id))
                .Select(id => filteredTaskMap[id])
                .ToList();

            var total = empTasks.Count;
            var completed = empTasks.Count(t => t.Status == TaskStatus.Done);
            var inProgress = empTasks.Count(t =>
                t.Status == TaskStatus.InProgress || t.Status == TaskStatus.Review);
            var overdue = empTasks.Count(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value.Date < today &&
                t.Status != TaskStatus.Done);
            var completedLate = empTasks.Count(t =>
                t.Status == TaskStatus.Done &&
                t.DueDate.HasValue &&
                t.CompletedDate.HasValue &&
                t.CompletedDate.Value.Date > t.DueDate.Value.Date);

            var rate = total > 0
                ? (int)Math.Round(completed * 100.0 / total)
                : 0;

            string evaluation;
            string badgeColor;

            if (total == 0)
            {
                evaluation = "Chưa giao việc";
                badgeColor = "secondary";
            }
            else if (rate >= 90 && overdue == 0 && completedLate == 0)
            {
                evaluation = "Xuất sắc";
                badgeColor = "success";
            }
            else if (rate >= 75)
            {
                evaluation = completedLate > 0 ? $"Tốt ({completedLate} hoàn thành trễ)" : "Tốt";
                badgeColor = "success";
            }
            else if (rate >= 50)
            {
                evaluation = completedLate > 0 ? $"Khá ({completedLate} hoàn thành trễ)" : "Khá";
                badgeColor = "warning";
            }
            else
            {
                evaluation = "Cần chú ý";
                badgeColor = "danger";
            }

            result.Add(new EmployeePerformanceReportItemDto(
                EmployeeId: emp.Id,
                UserId: emp.UserId,
                EmployeeCode: emp.EmployeeCode,
                FullName: emp.FullName,
                DepartmentId: emp.DepartmentId,
                DepartmentName: deptLookup.GetValueOrDefault(emp.DepartmentId, "Chưa phân phòng ban"),
                TotalAssignedTasks: total,
                CompletedTasks: completed,
                InProgressTasks: inProgress,
                OverdueTasks: overdue,
                CompletionRate: rate,
                Evaluation: evaluation,
                BadgeColor: badgeColor));
        }

        return result
            .OrderByDescending(e => e.TotalAssignedTasks > 0 ? 1 : 0)
            .ThenByDescending(e => e.CompletionRate)
            .ThenByDescending(e => e.CompletedTasks)
            .ToList();
    }

    private static IReadOnlyList<DepartmentPerformanceReportItemDto> BuildDepartmentPerformance(
        ReportSnapshot snapshot,
        DateTime now)
    {
        var today = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc(now);
        var result = new List<DepartmentPerformanceReportItemDto>();

        foreach (var dept in snapshot.FilteredDepartments)
        {
            var deptProjects = snapshot.FilteredProjects
                .Where(p => p.DepartmentId == dept.Id)
                .ToList();

            var deptProjectIds = deptProjects.Select(p => p.Id).ToHashSet();

            var deptTasks = snapshot.FilteredTasks
                .Where(t => deptProjectIds.Contains(t.ProjectId))
                .ToList();

            var activeEmps = snapshot.AllEmployees.Count(e => e.DepartmentId == dept.Id);
            var totalTasks = deptTasks.Count;
            var completedTasks = deptTasks.Count(t => t.Status == TaskStatus.Done);
            var inProgressTasks = deptTasks.Count(t =>
                t.Status == TaskStatus.InProgress || t.Status == TaskStatus.Review);
            var overdueTasks = deptTasks.Count(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value < today &&
                t.Status != TaskStatus.Done);

            var completionRate = totalTasks > 0
                ? (int)Math.Round(completedTasks * 100.0 / totalTasks)
                : 0;

            string badgeColor = completionRate >= 80
                ? "success"
                : (completionRate >= 60 ? "warning" : (totalTasks > 0 ? "info" : "secondary"));

            result.Add(new DepartmentPerformanceReportItemDto(
                DepartmentId: dept.Id,
                DepartmentCode: dept.Code,
                DepartmentName: dept.Name,
                ActiveEmployeesCount: activeEmps,
                TotalProjects: deptProjects.Count,
                TotalTasks: totalTasks,
                CompletedTasks: completedTasks,
                InProgressTasks: inProgressTasks,
                OverdueTasks: overdueTasks,
                CompletionRate: completionRate,
                BadgeColor: badgeColor));
        }

        return result
            .OrderByDescending(d => d.CompletionRate)
            .ThenByDescending(d => d.TotalTasks)
            .ToList();
    }

    private static TasksOverTimeReportDto BuildTasksOverTime(
        ReportSnapshot snapshot,
        ReportFilterInput filter,
        DateTime now)
    {
        var today = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc(now);
        var points = new List<TasksOverTimePointDto>();
        string rangeLabel;

        // If user selected a short date range (<= 45 days), group by day or week
        if (filter.FromDate.HasValue && filter.ToDate.HasValue)
        {
            var start = filter.FromDate.Value.Date;
            var end = filter.ToDate.Value.Date;
            if (end < start)
                (start, end) = (end, start);

            var totalDays = (end - start).TotalDays + 1;
            rangeLabel = $"{start:dd/MM/yyyy} - {end:dd/MM/yyyy}";

            if (totalDays <= 14)
            {
                for (var day = start; day <= end; day = day.AddDays(1))
                {
                    var nextDay = day.AddDays(1);
                    var created = snapshot.FilteredTasks.Count(t =>
                        t.CreatedAt >= day && t.CreatedAt < nextDay);
                    var completed = snapshot.FilteredTasks.Count(t =>
                        t.Status == TaskStatus.Done &&
                        ((t.CompletedDate ?? t.CreatedAt) >= day && (t.CompletedDate ?? t.CreatedAt) < nextDay));
                    var overdue = snapshot.FilteredTasks.Count(t =>
                        t.DueDate.HasValue &&
                        t.DueDate.Value >= day &&
                        t.DueDate.Value < nextDay &&
                        t.DueDate.Value < today &&
                        t.Status != TaskStatus.Done);

                    points.Add(new TasksOverTimePointDto(
                        Label: $"{day:dd/MM}",
                        PeriodKey: $"{day:yyyy-MM-dd}",
                        CreatedCount: created,
                        CompletedCount: completed,
                        OverdueCount: overdue));
                }

                return new TasksOverTimeReportDto(points, rangeLabel, "Tasks + Projects", now);
            }

            if (totalDays <= 90)
            {
                var cursor = start;
                var weekIndex = 1;
                while (cursor <= end)
                {
                    var bucketEnd = cursor.AddDays(7);
                    if (bucketEnd > end.AddDays(1))
                        bucketEnd = end.AddDays(1);

                    var created = snapshot.FilteredTasks.Count(t =>
                        t.CreatedAt >= cursor && t.CreatedAt < bucketEnd);
                    var completed = snapshot.FilteredTasks.Count(t =>
                        t.Status == TaskStatus.Done &&
                        ((t.CompletedDate ?? t.CreatedAt) >= cursor && (t.CompletedDate ?? t.CreatedAt) < bucketEnd));
                    var overdue = snapshot.FilteredTasks.Count(t =>
                        t.DueDate.HasValue &&
                        t.DueDate.Value >= cursor &&
                        t.DueDate.Value < bucketEnd &&
                        t.DueDate.Value < today &&
                        t.Status != TaskStatus.Done);

                    points.Add(new TasksOverTimePointDto(
                        Label: $"Tuần {weekIndex} ({cursor:dd/MM})",
                        PeriodKey: $"{cursor:yyyy-MM-dd}",
                        CreatedCount: created,
                        CompletedCount: completed,
                        OverdueCount: overdue));

                    cursor = bucketEnd;
                    weekIndex++;
                }

                return new TasksOverTimeReportDto(points, rangeLabel, "Tasks + Projects", now);
            }
        }

        // Default: 7 recent months (matching "Tháng 1 .. Tháng 7" / "7 months" in Reports.tsx)
        var currentMonthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthsCount = 7;
        rangeLabel = "7 tháng gần đây";

        // Use filtered tasks (ignoring narrow date filter if none was provided)
        var sourceTasks = snapshot.FilteredTasks;

        for (var i = monthsCount - 1; i >= 0; i--)
        {
            var monthStart = currentMonthStart.AddMonths(-i);
            var monthEnd = monthStart.AddMonths(1);

            var created = sourceTasks.Count(t =>
                t.CreatedAt >= monthStart && t.CreatedAt < monthEnd);

            var completed = sourceTasks.Count(t =>
                t.Status == TaskStatus.Done &&
                ((t.CompletedDate ?? t.CreatedAt) >= monthStart &&
                 (t.CompletedDate ?? t.CreatedAt) < monthEnd));

            var overdue = sourceTasks.Count(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value >= monthStart &&
                t.DueDate.Value < monthEnd &&
                t.DueDate.Value < today &&
                t.Status != TaskStatus.Done);

            points.Add(new TasksOverTimePointDto(
                Label: $"Tháng {monthStart.Month}/{monthStart.Year}",
                PeriodKey: $"{monthStart:yyyy-MM}",
                CreatedCount: created,
                CompletedCount: completed,
                OverdueCount: overdue));
        }

        return new TasksOverTimeReportDto(
            Points: points,
            RangeLabel: rangeLabel,
            SourceLabel: "Tasks + Projects",
            GeneratedAt: now);
    }
}

