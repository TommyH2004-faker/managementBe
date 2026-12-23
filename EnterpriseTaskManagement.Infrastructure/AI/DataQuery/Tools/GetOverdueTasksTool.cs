using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;

public sealed class GetOverdueTasksTool : ITool
{
    public string Name => "GetOverdueTasks";
    public string Description => "Lấy danh sách các công việc đang bị quá hạn so với DueDate";

    public async Task<object?> ExecuteAsync(
        Dictionary<string, string> parameters,
        AIQueryContext context,
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        parameters.TryGetValue("projectName", out var projectName);

        var startOfTodayUtc = VietnamTime.GetTodayUtc();

        // Xác định danh sách dự án người dùng được phép truy cập
        IQueryable<Guid> allowedProjectQuery;
        if (context.IsAdmin)
        {
            allowedProjectQuery = dbContext.Projects.Where(p => !p.IsDeleted).Select(p => p.Id);
        }
        else
        {
            allowedProjectQuery = dbContext.Projects
                .Where(p => !p.IsDeleted &&
                    (p.ManagerId == context.UserId ||
                     (context.EmployeeId.HasValue && p.ManagerId == context.EmployeeId.Value) ||
                     dbContext.ProjectMembers.Any(m =>
                        m.ProjectId == p.Id &&
                        m.IsActive &&
                        (m.EmployeeId == context.UserId || (context.EmployeeId.HasValue && m.EmployeeId == context.EmployeeId.Value)))))
                .Select(p => p.Id);
        }

        var query = from t in dbContext.TaskItems
                    join p in dbContext.Projects on t.ProjectId equals p.Id
                    where allowedProjectQuery.Contains(t.ProjectId)
                       && !t.IsDeleted
                       && !t.IsArchived
                       && t.DueDate.HasValue
                       && t.DueDate.Value < startOfTodayUtc
                       && t.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done
                    select new { Task = t, Project = p };

        if (!string.IsNullOrWhiteSpace(projectName))
        {
            var pTerm = projectName.Trim().ToLower();
            query = query.Where(x => x.Project.Name.ToLower().Contains(pTerm) || x.Project.Code.ToLower().Contains(pTerm));
        }

        var tasks = await query
            .OrderBy(x => x.Task.DueDate)
            .Take(20)
            .Select(x => new
            {
                TaskId = x.Task.Id,
                Title = x.Task.Title,
                ProjectName = x.Project.Name,
                Status = x.Task.Status.ToString(),
                DueDate = x.Task.DueDate,
                Progress = x.Task.Progress
            })
            .ToListAsync(cancellationToken);

        return new
        {
            TotalOverdue = tasks.Count,
            FilterProject = projectName,
            Tasks = tasks
        };
    }
}
