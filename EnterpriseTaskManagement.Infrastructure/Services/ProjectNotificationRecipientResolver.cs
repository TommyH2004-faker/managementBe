using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Services;

public sealed class ProjectNotificationRecipientResolver
    : IProjectNotificationRecipientResolver
{
    private readonly ApplicationDbContext _db;

    public ProjectNotificationRecipientResolver(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyCollection<Guid>> ResolveActiveMembersAsync(
        Guid projectId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var candidateIds = await _db.ProjectMembers
            .AsNoTracking()
            .Where(x => x.ProjectId == projectId && x.IsActive)
            .Select(x => x.EmployeeId)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToListAsync(cancellationToken);

        var managerId = await _db.Projects
            .AsNoTracking()
            .Where(x => x.Id == projectId)
            .Select(x => x.ManagerId)
            .SingleOrDefaultAsync(cancellationToken);

        if (managerId != Guid.Empty)
            candidateIds.Add(managerId);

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
