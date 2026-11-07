using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;

public sealed class GetEmployeeWorkloadTool : ITool
{
    public string Name => "GetEmployeeWorkload";
    public string Description => "Thống kê khối lượng công việc, số task đang nhận và quá hạn của nhân viên";

    public async Task<object?> ExecuteAsync(
        Dictionary<string, string> parameters,
        AIQueryContext context,
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        parameters.TryGetValue("employeeName", out var employeeName);

        Guid targetEmployeeId;
        string targetFullName;

        if (string.IsNullOrWhiteSpace(employeeName))
        {
            if (context.EmployeeId == null || context.EmployeeId == Guid.Empty)
            {
                return new { Error = "Không tìm thấy hồ sơ nhân viên của tài khoản đang đăng nhập." };
            }
            targetEmployeeId = context.EmployeeId.Value;
            var me = await dbContext.EmployeeProfiles.FirstOrDefaultAsync(e => e.Id == targetEmployeeId, cancellationToken);
            targetFullName = me?.FullName ?? "Bạn";
        }
        else
        {
            var term = employeeName.Trim().ToLower();
            var empQuery = dbContext.EmployeeProfiles.AsQueryable();

            if (!context.IsAdmin && context.DepartmentId.HasValue)
            {
                empQuery = empQuery.Where(e => e.DepartmentId == context.DepartmentId.Value);
            }

            var matched = await empQuery.FirstOrDefaultAsync(e =>
                e.FullName.ToLower().Contains(term) || e.EmployeeCode.ToLower().Contains(term),
                cancellationToken);

            if (matched == null)
            {
                return new { Error = $"Không tìm thấy nhân viên '{employeeName}' trong phạm vi quyền hạn của bạn." };
            }

            targetEmployeeId = matched.Id;
            targetFullName = matched.FullName;
        }

        var assignedTaskIds = await dbContext.TaskAssignments
            .Where(a => a.EmployeeId == targetEmployeeId && a.IsActive)
            .Select(a => a.TaskId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var tasks = await dbContext.TaskItems
            .Where(t => assignedTaskIds.Contains(t.Id) && !t.IsDeleted && !t.IsArchived)
            .Select(t => new { t.Status, t.DueDate })
            .ToListAsync(cancellationToken);

        var total = tasks.Count;
        var todo = tasks.Count(t => t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.Todo);
        var inProgress = tasks.Count(t => t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.InProgress);
        var review = tasks.Count(t => t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.Review);
        var done = tasks.Count(t => t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.Done);
        var overdue = tasks.Count(t => t.DueDate.HasValue && t.DueDate.Value < DateTime.UtcNow && t.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done);

        return new
        {
            EmployeeName = targetFullName,
            TotalAssignedTasks = total,
            ActiveTasks = todo + inProgress + review,
            TodoCount = todo,
            InProgressCount = inProgress,
            ReviewCount = review,
            DoneCount = done,
            OverdueCount = overdue
        };
    }
}

