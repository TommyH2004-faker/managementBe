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

        var candidateIds = new HashSet<Guid>();
        if (task.ReporterId != Guid.Empty)
            candidateIds.Add(task.ReporterId);

        var managerId = await _db.Projects
            .AsNoTracking()
            .Where(x => x.Id == task.ProjectId)
            .Select(x => x.ManagerId)
            .SingleOrDefaultAsync(cancellationToken);

        if (managerId != Guid.Empty)
            candidateIds.Add(managerId);

        var assigneeIds = await _db.TaskAssignments
            .AsNoTracking()
            .Where(x => x.TaskId == taskId && x.IsActive)
            .Select(x => x.EmployeeId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var id in assigneeIds.Where(x => x != Guid.Empty))
            candidateIds.Add(id);

        var watcherIds = await _db.TaskWatchers
            .AsNoTracking()
            .Where(x => x.TaskId == taskId && x.IsActive)
            .Select(x => x.EmployeeId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var id in watcherIds.Where(x => x != Guid.Empty))
            candidateIds.Add(id);

        if (candidateIds.Count == 0)
            return Array.Empty<Guid>();

        var userIdsFromProfiles = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(x => x.IsActive && (candidateIds.Contains(x.Id) || candidateIds.Contains(x.UserId)))
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        var directUserIds = await _db.Users
            .AsNoTracking()
            .Where(u => candidateIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        return userIdsFromProfiles
            .Concat(directUserIds)
            .Where(x => x != Guid.Empty && x != actorUserId)
            .Distinct()
            .ToArray();
    }
}
