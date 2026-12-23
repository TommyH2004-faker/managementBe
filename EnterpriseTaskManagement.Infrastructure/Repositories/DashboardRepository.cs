
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

using TaskStatus =
    EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

using TaskPriority =
    EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskPriority;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class DashboardRepository : IDashboardRepository
{
    private readonly ApplicationDbContext _db;
    private readonly IProjectAccessService _projectAccess;
    private readonly ICurrentUser? _currentUser;

    public DashboardRepository(
        ApplicationDbContext db,
        IProjectAccessService projectAccess,
        ICurrentUser? currentUser = null)
    {
        _db = db;
        _projectAccess = projectAccess;
        _currentUser = currentUser;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        CancellationToken cancellationToken = default,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        // =====================================================
        // 1. XÁC ĐỊNH KHOẢNG THỜI GIAN
        // =====================================================
        // Mặc định không giới hạn CreatedAt; khoảng 28 ngày chỉ dùng cho thẻ hoàn thành gần đây.
        // Các mốc ngày sử dụng UTC để nhất quán với dữ liệu.

        var now = DateTime.UtcNow;
        var today = VietnamTime.GetTodayUtc(now);

        DateTime startDate;
        DateTime endDate;

        if (fromDate.HasValue != toDate.HasValue)
        {
            throw new ArgumentException(
                "fromDate và toDate phải được truyền cùng nhau.");
        }

        if (fromDate.HasValue && toDate.HasValue)
        {
            startDate = DateTime.SpecifyKind(
                fromDate.Value.Date,
                DateTimeKind.Utc);

            endDate = DateTime.SpecifyKind(
                toDate.Value.Date,
                DateTimeKind.Utc);

            if (startDate > endDate)
            {
                throw new ArgumentException(
                    "Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            }
        }
        else
        {
            startDate = today.AddDays(-27);
            endDate = today;
        }

        // Khoảng truy vấn: [startDate, endExclusive).
        // Bao gồm toàn bộ ngày kết thúc.
        var endExclusive = endDate.AddDays(1);

        var startOfToday = today;
        var startOfTomorrow = today.AddDays(1);

        // =====================================================
        // 2. TỔNG PHÒNG BAN ĐANG HOẠT ĐỘNG
        // =====================================================
        var totalDepartments = await _db.Departments
            .AsNoTracking()
            .CountAsync(
                department => department.IsActive && !department.IsDeleted,
                cancellationToken);

        // =====================================================
        // 3. TỔNG NHÂN VIÊN ĐANG HOẠT ĐỘNG
        // =====================================================
        var totalEmployees = await _db.EmployeeProfiles
            .AsNoTracking()
            .CountAsync(
                employee => employee.IsActive && !employee.IsDeleted,
                cancellationToken);

        // =====================================================
        // 4. TỔNG DỰ ÁN
        // =====================================================
        // Giữ nguyên quy tắc đếm hiện tại.
        var scopedProjectIds = _projectAccess
            .ApplyScope(_db.Projects)
            .Select(project => project.Id);

        var totalProjects = await _projectAccess
            .ApplyScope(_db.Projects)
            .AsNoTracking()
            .CountAsync(cancellationToken);

        // =====================================================
        // 5. QUERY TASK THEO KHOẢNG THỜI GIAN & PHẠM VI VAI TRÒ
        // =====================================================
        // Thống nhất với Tổng quan dự án: chỉ đếm công việc lá chưa xóa và chưa lưu trữ.
        // Với Nhân viên thường (không phải Admin / PM / Trưởng phòng), chỉ tính việc giao trực tiếp cho mình.
        bool isPersonalTaskScope = false;
        Guid? actorUserId = _currentUser?.UserId;
        Guid? actorEmpId = _currentUser?.EmployeeId;

        if (_currentUser is not null &&
            !_currentUser.IsAdmin &&
            actorUserId.HasValue &&
            actorUserId.Value != Guid.Empty)
        {
            var uid = actorUserId.Value;
            var isSupervisor = await _db.Projects
                    .AsNoTracking()
                    .AnyAsync(p =>
                        !p.IsDeleted &&
                        (p.ManagerId == uid ||
                         (actorEmpId.HasValue && p.ManagerId == actorEmpId.Value) ||
                         _db.EmployeeProfiles.Any(ep => ep.Id == p.ManagerId && ep.UserId == uid)),
                        cancellationToken)
                || await _db.Departments
                    .AsNoTracking()
                    .AnyAsync(d =>
                        d.IsActive &&
                        !d.IsDeleted &&
                        ((d.ManagerUserId.HasValue &&
                          (d.ManagerUserId.Value == uid ||
                           (actorEmpId.HasValue && d.ManagerUserId.Value == actorEmpId.Value))) ||
                         _db.DepartmentMembers.Any(dm =>
                             dm.DepartmentId == d.Id &&
                             dm.IsActive &&
                             dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head &&
                             dm.UserId == uid)),
                        cancellationToken);

            isPersonalTaskScope = !isSupervisor;
        }

        var baseScopedTasks = _db.TaskItems
            .AsNoTracking()
            .Where(task =>
                scopedProjectIds.Contains(task.ProjectId) &&
                !task.IsDeleted &&
                !task.IsArchived &&
                !_db.TaskItems.Any(child =>
                    child.ParentTaskId == task.Id &&
                    !child.IsDeleted &&
                    !child.IsArchived));

        if (isPersonalTaskScope && actorUserId.HasValue)
        {
            var uid = actorUserId.Value;
            baseScopedTasks = baseScopedTasks.Where(task =>
                _db.TaskAssignments.Any(a =>
                    a.TaskId == task.Id &&
                    a.IsActive &&
                    (a.EmployeeId == uid ||
                     (actorEmpId.HasValue && a.EmployeeId == actorEmpId.Value) ||
                     _db.EmployeeProfiles.Any(ep =>
                         ep.UserId == uid &&
                         a.EmployeeId == ep.Id))));
        }

        var tasksQuery = baseScopedTasks;

        if (fromDate.HasValue && toDate.HasValue)
        {
            tasksQuery = tasksQuery.Where(task =>
                task.CreatedAt >= startDate &&
                task.CreatedAt < endExclusive);
        }

        // =====================================================
        // 6. TỔNG TASK TRONG KỲ
        // =====================================================
        var totalTasks = await tasksQuery
            .CountAsync(cancellationToken);

        // =====================================================
        // 7. TASK ĐÃ HOÀN THÀNH
        // =====================================================
        var completedTasks = await tasksQuery
            .CountAsync(
                task => task.Status == TaskStatus.Done,
                cancellationToken);

        var completedTasksLast28Days = await baseScopedTasks
            .CountAsync(
                task =>
                    task.Status == TaskStatus.Done &&
                    task.CompletedDate.HasValue &&
                    task.CompletedDate.Value >= today.AddDays(-27) &&
                    task.CompletedDate.Value < startOfTomorrow,
                cancellationToken);

        // =====================================================
        // 8. TASK ĐANG THỰC HIỆN
        // =====================================================
        var inProgressTasks = await tasksQuery
            .CountAsync(
                task => task.Status == TaskStatus.InProgress,
                cancellationToken);

        // =====================================================
        // 9. TASK QUÁ HẠN
        // =====================================================
        // Task thuộc kỳ lọc, chưa hoàn thành và DueDate
        // trước đầu ngày UTC hiện tại.
        var overdueTasks = await tasksQuery
            .CountAsync(
                task =>
                    task.DueDate.HasValue &&
                    task.DueDate.Value < startOfToday &&
                    task.Status != TaskStatus.Done,
                cancellationToken);

        // =====================================================
        // 10. TASK ĐẾN HẠN HÔM NAY
        // =====================================================
        var tasksDueToday = await tasksQuery
            .CountAsync(
                task =>
                    task.DueDate.HasValue &&
                    task.DueDate.Value >= startOfToday &&
                    task.DueDate.Value < startOfTomorrow &&
                    task.Status != TaskStatus.Done,
                cancellationToken);

        // =====================================================
        // 11. BIỂU ĐỒ TASK THEO TRẠNG THÁI
        // =====================================================
        var groupedStatuses = await tasksQuery
            .GroupBy(task => task.Status)
            .Select(group => new
            {
                Status = group.Key,
                Count = group.Count()
            })
            .ToListAsync(cancellationToken);

        var tasksByStatus = groupedStatuses
            .Select(item => new DashboardTaskStatusDto(
                item.Status.ToString(),
                item.Count))
            .OrderBy(item => item.Status)
            .ToList();

        // =====================================================
        // 12. BIỂU ĐỒ TASK THEO MỨC ĐỘ ƯU TIÊN
        // =====================================================
        var groupedPriorities = await tasksQuery
            .GroupBy(task => task.Priority)
            .Select(group => new
            {
                Priority = group.Key,
                Count = group.Count()
            })
            .ToListAsync(cancellationToken);

        // Trả về đủ Low, Medium, High, kể cả khi count = 0.
        var tasksByPriority = new[]
            {
                TaskPriority.Low,
                TaskPriority.Medium,
                TaskPriority.High
            }
            .Select(priority => new DashboardTaskPriorityDto(
                priority.ToString(),
                groupedPriorities
                    .Where(item => item.Priority == priority)
                    .Select(item => item.Count)
                    .FirstOrDefault()))
            .ToList();

        // =====================================================
        // 13. TRẢ KẾT QUẢ DASHBOARD
        // =====================================================
        return new DashboardSummaryDto(
            TotalDepartments: totalDepartments,
            TotalEmployees: totalEmployees,
            TotalProjects: totalProjects,
            TotalTasks: totalTasks,
            CompletedTasks: completedTasks,
            TasksCompletedLast28Days: completedTasksLast28Days,
            InProgressTasks: inProgressTasks,
            OverdueTasks: overdueTasks,
            TasksDueToday: tasksDueToday,
            TasksByStatus: tasksByStatus,
            TasksByPriority: tasksByPriority,
            IsPersonalTaskScope: isPersonalTaskScope
        );
    }

    public async Task<DashboardWeeklyTrendResponse> GetWeeklyTrendAsync(
        CancellationToken cancellationToken = default,
        int numberOfWeeks = 4,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var now = DateTime.UtcNow;
        var today = VietnamTime.GetTodayUtc(now);

        DateTime overallStartDate;
        DateTime overallEndDate;
        var intervals = new List<(DateTime Start, DateTime End, string Label)>();

        if (fromDate.HasValue && toDate.HasValue)
        {
            var startUtc = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc);
            var endUtc = DateTime.SpecifyKind(toDate.Value.Date, DateTimeKind.Utc);

            if (startUtc > endUtc)
            {
                (startUtc, endUtc) = (endUtc, startUtc);
            }

            overallStartDate = startUtc;
            overallEndDate = endUtc.AddDays(1);

            int totalDays = (int)(endUtc - startUtc).TotalDays + 1;

            if (totalDays <= 14)
            {
                for (int d = 0; d < totalDays; d++)
                {
                    var dayStart = startUtc.AddDays(d);
                    var dayEnd = dayStart.AddDays(1);
                    string label = dayStart.ToString("dd/MM");
                    intervals.Add((dayStart, dayEnd, label));
                }
            }
            else
            {
                int bucketCount = (int)Math.Ceiling(totalDays / 7.0);
                for (int b = 0; b < bucketCount; b++)
                {
                    var bStart = startUtc.AddDays(b * 7);
                    var bEnd = bStart.AddDays(7);
                    if (bEnd > overallEndDate)
                    {
                        bEnd = overallEndDate;
                    }
                    var labelEnd = bEnd.AddDays(-1);
                    string label = $"Tuần {b + 1} ({bStart:dd/MM} - {labelEnd:dd/MM})";
                    intervals.Add((bStart, bEnd, label));
                }
            }
        }
        else
        {
            if (numberOfWeeks <= 0) numberOfWeeks = 4;

            overallStartDate = today.AddDays(-((numberOfWeeks * 7) - 1));
            overallEndDate = today.AddDays(1);

            for (int i = 0; i < numberOfWeeks; i++)
            {
                var weekStart = today.AddDays(-((numberOfWeeks - i) * 7 - 1));
                var weekEnd = weekStart.AddDays(7);
                var labelEndDate = weekEnd.AddDays(-1);
                string weekLabel = $"Tuần {i + 1} ({weekStart:dd/MM} - {labelEndDate:dd/MM})";
                intervals.Add((weekStart, weekEnd, weekLabel));
            }
        }

        var scopedProjectIds = _projectAccess
            .ApplyScope(_db.Projects)
            .Select(project => project.Id);

        var recentTasks = await _db.TaskItems
            .AsNoTracking()
            .Where(t => scopedProjectIds.Contains(t.ProjectId) &&
                        !t.IsDeleted &&
                        !t.IsArchived &&
                        ((t.CreatedAt >= overallStartDate && t.CreatedAt < overallEndDate) ||
                         (t.CompletedDate.HasValue && t.CompletedDate.Value >= overallStartDate && t.CompletedDate.Value < overallEndDate)))
            .Select(t => new
            {
                t.Id,
                t.CreatedAt,
                t.CompletedDate,
                t.Status
            })
            .ToListAsync(cancellationToken);

        var weekList = new List<DashboardWeeklyTrendDto>();

        for (int i = 0; i < intervals.Count; i++)
        {
            var (iStart, iEnd, iLabel) = intervals[i];

            var createdInInterval = recentTasks.Count(t => t.CreatedAt >= iStart && t.CreatedAt < iEnd);

            var completedInInterval = recentTasks.Count(t =>
                t.Status == TaskStatus.Done &&
                ((t.CompletedDate.HasValue && t.CompletedDate.Value >= iStart && t.CompletedDate.Value < iEnd) ||
                 (!t.CompletedDate.HasValue && t.CreatedAt >= iStart && t.CreatedAt < iEnd)));

            weekList.Add(new DashboardWeeklyTrendDto(
                WeekNumber: i + 1,
                WeekLabel: iLabel,
                StartDate: iStart,
                EndDate: iEnd.AddDays(-1),
                TasksCreated: createdInInterval,
                TasksCompleted: completedInInterval
            ));
        }

        int totalCreated = weekList.Sum(w => w.TasksCreated);
        int totalCompleted = weekList.Sum(w => w.TasksCompleted);

        return new DashboardWeeklyTrendResponse(
            TotalTasksCreated: totalCreated,
            TotalTasksCompleted: totalCompleted,
            Weeks: weekList
        );
    }
}
