using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;

public sealed class GetProjectProgressTool : ITool
{
    public string Name => "GetProjectProgress";
    public string Description => "Xem thông tin chi tiết và tiến độ hoàn thành của một dự án";

    public async Task<object?> ExecuteAsync(
        Dictionary<string, string> parameters,
        AIQueryContext context,
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        parameters.TryGetValue("projectName", out var projectName);

        if (string.IsNullOrWhiteSpace(projectName))
        {
            return new { Error = "Vui lòng cung cấp tên hoặc mã dự án cần kiểm tra." };
        }

        var pTerm = projectName.Trim().ToLower();

        IQueryable<Guid> allowedProjectQuery = context.IsAdmin
            ? dbContext.Projects.Where(p => !p.IsDeleted).Select(p => p.Id)
            : dbContext.Projects
                .Where(p => !p.IsDeleted &&
                    (p.ManagerId == context.UserId ||
                     (context.EmployeeId.HasValue && p.ManagerId == context.EmployeeId.Value) ||
                     dbContext.ProjectMembers.Any(m =>
                        m.ProjectId == p.Id &&
                        m.IsActive &&
                        (m.EmployeeId == context.UserId || (context.EmployeeId.HasValue && m.EmployeeId == context.EmployeeId.Value)))))
                .Select(p => p.Id);

        var project = await dbContext.Projects
            .Where(p => allowedProjectQuery.Contains(p.Id) && !p.IsDeleted)
            .FirstOrDefaultAsync(p => p.Name.ToLower().Contains(pTerm) || p.Code.ToLower().Contains(pTerm), cancellationToken);

        if (project == null)
        {
            return new { Error = $"Không tìm thấy dự án phù hợp với từ khóa '{projectName}' hoặc bạn không có quyền xem dự án này." };
        }

        var tasks = await dbContext.TaskItems
            .Where(t => t.ProjectId == project.Id && !t.IsDeleted && !t.IsArchived)
            .Select(t => new { t.Status, t.Progress, t.DueDate })
            .ToListAsync(cancellationToken);

        var totalTasks = tasks.Count;
        var doneTasks = tasks.Count(t => t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.Done);
        var inProgressTasks = tasks.Count(t => t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.InProgress);
        var overdueTasks = tasks.Count(t => t.DueDate.HasValue && t.DueDate.Value < DateTime.UtcNow && t.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done);

        var avgProgress = totalTasks > 0
            ? Math.Round((double)doneTasks / totalTasks * 100, 1)
            : 0;

        return new
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            ProjectCode = project.Code,
            Status = project.Status.ToString(),
            StartDate = project.StartDate,
            EndDate = project.EndDate,
            TotalTasks = totalTasks,
            DoneTasks = doneTasks,
            InProgressTasks = inProgressTasks,
            OverdueTasks = overdueTasks,
            CompletionPercentage = $"{avgProgress}%"
        };
    }
}
