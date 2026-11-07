using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;

public sealed class GetMyTasksTool : ITool
{
    public string Name => "GetMyTasks";
    public string Description => "Lấy danh sách các công việc được phân công cho người dùng hiện tại";

    public async Task<object?> ExecuteAsync(
        Dictionary<string, string> parameters,
        AIQueryContext context,
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (context.EmployeeId == null || context.EmployeeId == Guid.Empty)
        {
            return new { Message = "Không tìm thấy hồ sơ nhân viên của tài khoản hiện tại.", Tasks = Array.Empty<object>() };
        }

        var taskIds = await dbContext.TaskAssignments
            .Where(a => a.EmployeeId == context.EmployeeId.Value && a.IsActive)
            .Select(a => a.TaskId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (taskIds.Count == 0)
        {
            return new { Total = 0, Tasks = Array.Empty<object>() };
        }

        var tasks = await (from t in dbContext.TaskItems
                           join p in dbContext.Projects on t.ProjectId equals p.Id
                           where taskIds.Contains(t.Id) && !t.IsDeleted && !t.IsArchived
                           orderby t.DueDate ascending
                           select new
                           {
                               TaskId = t.Id,
                               Title = t.Title,
                               ProjectName = p.Name,
                               Status = t.Status.ToString(),
                               Priority = t.Priority.ToString(),
                               Progress = t.Progress,
                               DueDate = t.DueDate
                           })
                           .Take(20)
                           .ToListAsync(cancellationToken);

        return new
        {
            Total = tasks.Count,
            Tasks = tasks
        };
    }
}

