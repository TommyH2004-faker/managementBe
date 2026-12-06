using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class RecycleBinRepository : IRecycleBinRepository
{
    private readonly ApplicationDbContext _db;

    public RecycleBinRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<RecycleBinSummaryDto> GetDeletedItemsAsync(Guid? managerUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var projectQuery = _db.Projects
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => p.IsDeleted);

        if (!isAdmin && managerUserId.HasValue)
        {
            projectQuery = projectQuery.Where(p => p.ManagerId == managerUserId.Value);
        }

        var deletedProjects = await projectQuery
            .OrderByDescending(p => p.DeletedAt)
            .ToListAsync(cancellationToken);

        var taskQuery = _db.TaskItems
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(t => t.IsDeleted);

        if (!isAdmin && managerUserId.HasValue)
        {
            var managedProjectIds = await _db.Projects
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(p => p.ManagerId == managerUserId.Value)
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);

            taskQuery = taskQuery.Where(t => managedProjectIds.Contains(t.ProjectId));
        }

        var deletedTasks = await taskQuery
            .OrderByDescending(t => t.DeletedAt)
            .ToListAsync(cancellationToken);

        var userIds = deletedProjects.Select(p => p.DeletedBy)
            .Concat(deletedTasks.Select(t => t.DeletedBy))
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var users = await _db.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName ?? u.Username.Value, cancellationToken);

        var taskProjectIds = deletedTasks.Select(t => t.ProjectId).Distinct().ToList();
        var allProjects = await _db.Projects
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => taskProjectIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var projectDtos = deletedProjects.Select(p => new DeletedProjectDto(
            p.Id,
            p.Code,
            p.Name,
            p.DeletedAt,
            p.DeletedBy.HasValue ? users.GetValueOrDefault(p.DeletedBy.Value, "Hệ thống") : "Hệ thống"
        )).ToList();

        var taskDtos = deletedTasks.Select(t => new DeletedTaskDto(
            t.Id,
            t.Title,
            t.ProjectId,
            allProjects.GetValueOrDefault(t.ProjectId, "Dự án"),
            t.DeletedAt,
            t.DeletedBy.HasValue ? users.GetValueOrDefault(t.DeletedBy.Value, "Hệ thống") : "Hệ thống"
        )).ToList();

        return new RecycleBinSummaryDto(projectDtos, taskDtos);
    }

    public async Task<Project?> GetDeletedProjectByIdAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await _db.Projects
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);
    }

    public async Task<TaskItem?> GetDeletedTaskByIdAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
    }

    public async Task<bool> IsParentProjectDeletedAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _db.Projects
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        return project != null && project.IsDeleted;
    }

    public async Task RestoreProjectAsync(Project project, CancellationToken cancellationToken = default)
    {
        project.Restore();
        _db.Projects.Update(project);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RestoreTaskAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        task.Restore();
        _db.TaskItems.Update(task);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task HardDeleteProjectAsync(Project project, CancellationToken cancellationToken = default)
    {
        var tasks = await _db.TaskItems
            .IgnoreQueryFilters()
            .Where(t => t.ProjectId == project.Id)
            .ToListAsync(cancellationToken);

        foreach (var task in tasks)
        {
            await CleanUpTaskChildRecordsAsync(task.Id, cancellationToken);
        }

        _db.TaskItems.RemoveRange(tasks);
        _db.Projects.Remove(project);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task HardDeleteTaskAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        await CleanUpTaskChildRecordsAsync(task.Id, cancellationToken);
        _db.TaskItems.Remove(task);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task CleanUpTaskChildRecordsAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var workLogs = await _db.WorkLogs.IgnoreQueryFilters().Where(w => w.TaskId == taskId).ToListAsync(cancellationToken);
        var deps = await _db.TaskDependencies.Where(d => d.PredecessorTaskId == taskId || d.SuccessorTaskId == taskId).ToListAsync(cancellationToken);
        var watchers = await _db.TaskWatchers.Where(w => w.TaskId == taskId).ToListAsync(cancellationToken);
        var assignments = await _db.TaskAssignments.Where(a => a.TaskId == taskId).ToListAsync(cancellationToken);
        var labels = await _db.TaskLabels.Where(l => l.TaskId == taskId).ToListAsync(cancellationToken);
        var comments = await _db.TaskComments.Where(c => c.TaskId == taskId).ToListAsync(cancellationToken);
        var attachments = await _db.TaskAttachments.Where(a => a.TaskId == taskId).ToListAsync(cancellationToken);
        var checklists = await _db.Checklists.Include(c => c.Items).Where(c => c.TaskId == taskId).ToListAsync(cancellationToken);

        _db.WorkLogs.RemoveRange(workLogs);
        _db.TaskDependencies.RemoveRange(deps);
        _db.TaskWatchers.RemoveRange(watchers);
        _db.TaskAssignments.RemoveRange(assignments);
        _db.TaskLabels.RemoveRange(labels);
        _db.TaskComments.RemoveRange(comments);
        _db.TaskAttachments.RemoveRange(attachments);
        _db.Checklists.RemoveRange(checklists);
    }
}
