
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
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

    public DashboardRepository(
        ApplicationDbContext db,
        IProjectAccessService projectAccess)
    {
        _db = db;
        _projectAccess = projectAccess;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        CancellationToken cancellationToken = default,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        // =====================================================
        // 1. XÁC ĐỊNH KHOẢNG THỜI GIAN
        // =====================================================
        // Mặc định: 28 ngày theo lịch, bao gồm ngày hôm nay.
        // Các mốc ngày sử dụng UTC để nhất quán với dữ liệu.

        var now = DateTime.UtcNow;
        var today = now.Date;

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
                department => department.IsActive,
                cancellationToken);

        // =====================================================
        // 3. TỔNG NHÂN VIÊN ĐANG HOẠT ĐỘNG
        // =====================================================
        var totalEmployees = await _db.EmployeeProfiles
            .AsNoTracking()
            .CountAsync(
                employee => employee.IsActive,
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
        // 5. QUERY TASK THEO KHOẢNG THỜI GIAN
        // =====================================================
        // Giả định TaskItem có CreatedAt kiểu DateTime UTC.
        // Chỉ tính task chưa xóa và chưa lưu trữ.
        var tasksQuery = _db.TaskItems
            .AsNoTracking()
            .Where(task =>
                scopedProjectIds.Contains(task.ProjectId) &&
                !task.IsDeleted &&
                !task.IsArchived &&
                task.CreatedAt >= startDate &&
                task.CreatedAt < endExclusive);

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
            InProgressTasks: inProgressTasks,
            OverdueTasks: overdueTasks,
            TasksDueToday: tasksDueToday,
            TasksByStatus: tasksByStatus,
            TasksByPriority: tasksByPriority
        );
    }
}
