using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;

public sealed class GetProjectTasksTool : ITool
{
    public string Name => "GetProjectTasks";
    public string Description => "Liệt kê danh sách các công việc trong một dự án cụ thể";

    public async Task<object?> ExecuteAsync(
        Dictionary<string, string> parameters,
        AIQueryContext context,
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        parameters.TryGetValue("projectName", out var projectName);
        parameters.TryGetValue("status", out var statusStr);

        if (string.IsNullOrWhiteSpace(projectName))
        {
            return new { Error = "Vui lòng cung cấp tên hoặc mã dự án." };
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
            return new { Error = $"Không tìm thấy dự án '{projectName}' hoặc bạn không có quyền truy cập." };
        }

        var query = dbContext.TaskItems
            .Where(t => t.ProjectId == project.Id && !t.IsDeleted && !t.IsArchived);

        if (!string.IsNullOrWhiteSpace(statusStr))
        {
            var s = statusStr.Trim().ToLower();
            if (s is "done" or "hoàn thành")
                query = query.Where(t => t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.Done);
            else if (s is "inprogress" or "đang làm")
                query = query.Where(t => t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.InProgress);
            else if (s is "review")
                query = query.Where(t => t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.Review);
            else if (s is "todo")
                query = query.Where(t => t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.Todo);
        }

        var tasks = await query
            .OrderBy(t => t.DueDate)
            .Take(30)
            .Select(t => new
            {
                TaskId = t.Id,
                Title = t.Title,
                Status = t.Status.ToString(),
                Priority = t.Priority.ToString(),
                Progress = t.Progress,
                DueDate = t.DueDate
            })
            .ToListAsync(cancellationToken);

        return new
        {
            ProjectName = project.Name,
            TotalReturned = tasks.Count,
            Tasks = tasks
        };
    }
}
