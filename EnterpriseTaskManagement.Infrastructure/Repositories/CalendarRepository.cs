using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class CalendarRepository : ICalendarRepository
{
    private readonly ApplicationDbContext _db;
    private readonly IProjectAccessService _projectAccessService;

    public CalendarRepository(ApplicationDbContext db, IProjectAccessService projectAccessService)
    {
        _db = db;
        _projectAccessService = projectAccessService;
    }

    public async Task<IReadOnlyList<CalendarTaskDto>> GetCalendarTasksAsync(
        DateTime startDate,
        DateTime endDate,
        Guid? projectId,
        bool onlyMine,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var scopedProjectsQuery = _projectAccessService.ApplyScope(_db.Projects.AsNoTracking());

        if (projectId.HasValue && projectId.Value != Guid.Empty)
        {
            scopedProjectsQuery = scopedProjectsQuery.Where(p => p.Id == projectId.Value);
        }

        var allowedProjectIds = await scopedProjectsQuery.Select(p => p.Id).ToListAsync(cancellationToken);
        if (allowedProjectIds.Count == 0)
            return Array.Empty<CalendarTaskDto>();

        var tasksQuery = _db.TaskItems
            .AsNoTracking()
            .Where(t => allowedProjectIds.Contains(t.ProjectId) && !t.IsDeleted);

        tasksQuery = tasksQuery.Where(t =>
            (t.DueDate.HasValue && t.DueDate.Value >= startDate && t.DueDate.Value <= endDate) ||
            (t.StartDate.HasValue && t.StartDate.Value >= startDate && t.StartDate.Value <= endDate) ||
            (!t.StartDate.HasValue && !t.DueDate.HasValue && t.CreatedAt >= startDate && t.CreatedAt <= endDate));

        if (onlyMine)
        {
            var myTaskIds = await _db.TaskAssignments
                .AsNoTracking()
                .Where(a => a.EmployeeId == currentUserId && a.IsActive)
                .Select(a => a.TaskId)
                .ToListAsync(cancellationToken);

            tasksQuery = tasksQuery.Where(t => myTaskIds.Contains(t.Id) || t.ReporterId == currentUserId);
        }

        var tasks = await tasksQuery.ToListAsync(cancellationToken);
        var projectNames = await _db.Projects
            .AsNoTracking()
            .Where(p => allowedProjectIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        return tasks.Select(t => new CalendarTaskDto(
            t.Id,
            t.Title,
            t.ProjectId,
            projectNames.GetValueOrDefault(t.ProjectId, "Dự án"),
            t.StartDate,
            t.DueDate,
            t.Status,
            t.Priority,
            t.IsOverdue,
            t.Progress,
            t.CreatedAt
        )).ToList();
    }
}
