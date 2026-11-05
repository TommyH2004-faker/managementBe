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
        var memberIds = await _db.ProjectMembers
            .AsNoTracking()
            .Where(x => x.ProjectId == projectId && x.IsActive)
            .Select(x => x.EmployeeId)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToListAsync(cancellationToken);

        var memberUserIds = await _db.EmployeeProfiles
            .Where(x => memberIds.Contains(x.Id) && x.IsActive)
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        memberUserIds.AddRange(memberIds);

        var managerUserId = await _db.Projects
            .Where(x => x.Id == projectId)
            .Join(
                _db.EmployeeProfiles,
                project => project.ManagerId,
                employee => employee.Id,
                (_, employee) => employee.UserId)
            .SingleOrDefaultAsync(cancellationToken);

        if (managerUserId != Guid.Empty)
            memberUserIds.Add(managerUserId);

        return memberUserIds
            .Where(x => x != actorUserId)
            .Distinct()
            .ToArray();
    }
}
