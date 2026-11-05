using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Services;

public sealed class TaskNotificationRecipientResolver : ITaskNotificationRecipientResolver
{
    private readonly ApplicationDbContext _db;

    public TaskNotificationRecipientResolver(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyCollection<Guid>> ResolveAsync(
        Guid taskId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems
            .AsNoTracking()
            .Where(x => x.Id == taskId)
            .Select(x => new { x.ProjectId, x.ReporterId })
            .SingleOrDefaultAsync(cancellationToken);

        if (task is null)
            return Array.Empty<Guid>();

        var userIds = new HashSet<Guid>();
        if (task.ReporterId != Guid.Empty)
            userIds.Add(task.ReporterId);

        var managerUserId = await _db.Projects
            .Where(x => x.Id == task.ProjectId)
            .Join(
                _db.EmployeeProfiles,
                project => project.ManagerId,
                employee => employee.Id,
                (_, employee) => employee.UserId)
            .SingleOrDefaultAsync(cancellationToken);

        if (managerUserId != Guid.Empty)
            userIds.Add(managerUserId);

        var assigneeEmployeeIds = await _db.TaskAssignments
            .Where(x => x.TaskId == taskId && x.IsActive)
            .Select(x => x.EmployeeId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var assigneeUserIds = await _db.EmployeeProfiles
            .Where(x => assigneeEmployeeIds.Contains(x.Id) && x.IsActive)
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        foreach (var userId in assigneeUserIds.Where(x => x != Guid.Empty))
            userIds.Add(userId);

        userIds.Remove(actorUserId);
        return userIds.ToArray();
    }
}
