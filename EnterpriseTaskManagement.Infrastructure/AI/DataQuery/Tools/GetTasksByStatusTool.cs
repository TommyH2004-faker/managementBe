using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;

public sealed class GetTasksByStatusTool : ITool
{
    public string Name => "GetTasksByStatus";
    public string Description => "Lấy danh sách các công việc theo trạng thái (Todo, InProgress, Review, Done)";

    public async Task<object?> ExecuteAsync(
        Dictionary<string, string> parameters,
        AIQueryContext context,
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        parameters.TryGetValue("status", out var statusStr);
        parameters.TryGetValue("projectName", out var projectName);

        var status = ParseStatus(statusStr);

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

        var query = from t in dbContext.TaskItems
                    join p in dbContext.Projects on t.ProjectId equals p.Id
                    where allowedProjectQuery.Contains(t.ProjectId)
                       && !t.IsDeleted
                       && !t.IsArchived
                       && t.Status == status
                    select new { Task = t, Project = p };

        if (!string.IsNullOrWhiteSpace(projectName))
        {
            var pTerm = projectName.Trim().ToLower();
            query = query.Where(x => x.Project.Name.ToLower().Contains(pTerm) || x.Project.Code.ToLower().Contains(pTerm));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var tasks = await query
            .OrderByDescending(x => x.Task.CreatedAt)
            .Take(20)
            .Select(x => new
            {
                TaskId = x.Task.Id,
                Title = x.Task.Title,
                ProjectName = x.Project.Name,
                Status = x.Task.Status.ToString(),
                Priority = x.Task.Priority.ToString(),
                Progress = x.Task.Progress,
                DueDate = x.Task.DueDate
            })
            .ToListAsync(cancellationToken);

        return new
        {
            StatusFilter = status.ToString(),
            TotalMatching = totalCount,
            SampleCount = tasks.Count,
            Tasks = tasks
        };
    }

    private static Domain.Enums.TaskManagementEnum.TaskStatus ParseStatus(string? statusStr)
    {
        if (string.IsNullOrWhiteSpace(statusStr))
            return Domain.Enums.TaskManagementEnum.TaskStatus.Todo;

        var s = statusStr.Trim().ToLowerInvariant();
        return s switch
        {
            "inprogress" or "in_progress" or "đang làm" => Domain.Enums.TaskManagementEnum.TaskStatus.InProgress,
            "review" or "đang review" or "kiểm tra" => Domain.Enums.TaskManagementEnum.TaskStatus.Review,
            "done" or "hoàn thành" or "xong" => Domain.Enums.TaskManagementEnum.TaskStatus.Done,
            _ => Domain.Enums.TaskManagementEnum.TaskStatus.Todo
        };
    }
}
