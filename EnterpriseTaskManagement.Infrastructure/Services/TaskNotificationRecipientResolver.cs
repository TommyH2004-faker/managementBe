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

        var project = await _db.Projects
            .AsNoTracking()
            .Where(x => x.Id == task.ProjectId)
            .Select(x => new { x.ManagerId })
            .SingleOrDefaultAsync(cancellationToken);

        if (project is null)
            return Array.Empty<Guid>();

        var candidateIds = new HashSet<Guid>();
        if (task.ReporterId != Guid.Empty)
            candidateIds.Add(task.ReporterId);

        if (project.ManagerId != Guid.Empty)
            candidateIds.Add(project.ManagerId);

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

        // Chỉ giữ những người vẫn đang là thành viên active hoặc Quản lý của Project
        var activeProjectCandidateIds = new HashSet<Guid>(
            await _db.ProjectMembers
                .AsNoTracking()
                .Where(x => x.ProjectId == task.ProjectId && x.IsActive)
                .Select(x => x.EmployeeId)
                .Where(x => x != Guid.Empty)
                .Distinct()
                .ToListAsync(cancellationToken));

        if (project.ManagerId != Guid.Empty)
            activeProjectCandidateIds.Add(project.ManagerId);

        if (activeProjectCandidateIds.Count == 0)
            return Array.Empty<Guid>();

        var resolvedCandidates = await ResolveToUserIdsAsync(candidateIds, cancellationToken);
        var activeProjectUserIds = await ResolveToUserIdsAsync(activeProjectCandidateIds, cancellationToken);

        return resolvedCandidates
            .Where(x => x != Guid.Empty && x != actorUserId && activeProjectUserIds.Contains(x))
            .Distinct()
            .ToArray();
    }

    public async Task<IReadOnlyCollection<Guid>> ResolveActiveAssigneesAsync(
        Guid taskId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems
            .AsNoTracking()
            .Where(x => x.Id == taskId)
            .Select(x => new { x.ProjectId })
            .SingleOrDefaultAsync(cancellationToken);

        if (task is null)
            return Array.Empty<Guid>();

        var project = await _db.Projects
            .AsNoTracking()
            .Where(x => x.Id == task.ProjectId && !x.IsDeleted)
            .Select(x => new { x.ManagerId })
            .SingleOrDefaultAsync(cancellationToken);

        if (project is null)
            return Array.Empty<Guid>();

        var assigneeIds = new HashSet<Guid>(
            await _db.TaskAssignments
                .AsNoTracking()
                .Where(x => x.TaskId == taskId && x.IsActive && x.EmployeeId != Guid.Empty)
                .Select(x => x.EmployeeId)
                .Distinct()
                .ToListAsync(cancellationToken));

        if (assigneeIds.Count == 0)
            return Array.Empty<Guid>();

        var activeProjectCandidateIds = new HashSet<Guid>(
            await _db.ProjectMembers
                .AsNoTracking()
                .Where(x => x.ProjectId == task.ProjectId && x.IsActive && x.EmployeeId != Guid.Empty)
                .Select(x => x.EmployeeId)
                .Distinct()
                .ToListAsync(cancellationToken));

        if (project.ManagerId != Guid.Empty)
            activeProjectCandidateIds.Add(project.ManagerId);

        if (activeProjectCandidateIds.Count == 0)
            return Array.Empty<Guid>();

        var resolvedAssignees = await ResolveToUserIdsAsync(assigneeIds, cancellationToken);
        var activeProjectUserIds = await ResolveToUserIdsAsync(activeProjectCandidateIds, cancellationToken);

        return resolvedAssignees
            .Where(x => x != Guid.Empty && x != actorUserId && activeProjectUserIds.Contains(x))
            .Distinct()
            .ToArray();
    }

    public async Task<Guid?> ResolveProjectManagerUserIdAsync(
        Guid taskId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var projectId = await _db.TaskItems
            .AsNoTracking()
            .Where(x => x.Id == taskId)
            .Select(x => (Guid?)x.ProjectId)
            .SingleOrDefaultAsync(cancellationToken);

        if (!projectId.HasValue || projectId.Value == Guid.Empty)
            return null;

        var managerId = await _db.Projects
            .AsNoTracking()
            .Where(x => x.Id == projectId.Value && !x.IsDeleted)
            .Select(x => x.ManagerId)
            .SingleOrDefaultAsync(cancellationToken);

        if (managerId == Guid.Empty)
            return null;

        var resolved = await ResolveToUserIdsAsync(new HashSet<Guid> { managerId }, cancellationToken);
        var managerUserId = resolved.FirstOrDefault(id => id != Guid.Empty);
        if (managerUserId == Guid.Empty || managerUserId == actorUserId)
            return null;

        return managerUserId;
    }

    private async Task<HashSet<Guid>> ResolveToUserIdsAsync(
        HashSet<Guid> ids,
        CancellationToken cancellationToken)
    {
        var userIdsFromProfiles = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(x => x.IsActive && (ids.Contains(x.Id) || ids.Contains(x.UserId)))
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        var directUserIds = await _db.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        var result = new HashSet<Guid>();
        foreach (var id in userIdsFromProfiles.Concat(directUserIds))
        {
            if (id != Guid.Empty)
                result.Add(id);
        }

        return result;
    }
}
