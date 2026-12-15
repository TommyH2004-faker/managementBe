using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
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

    private async Task<HashSet<Guid>> ResolveUserAndEmployeeIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var ids = new HashSet<Guid> { userId };
        var profile = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(ep => ep.UserId == userId || ep.Id == userId)
            .Select(ep => new { ep.Id, ep.UserId })
            .FirstOrDefaultAsync(cancellationToken);

        if (profile is not null)
        {
            ids.Add(profile.Id);
            if (profile.UserId != Guid.Empty)
            {
                ids.Add(profile.UserId);
            }
        }

        return ids;
    }

    private async Task<List<Guid>> GetManagedDepartmentIdsAsync(HashSet<Guid> candidateIds, CancellationToken cancellationToken)
    {
        var directDeptIds = await _db.Departments
            .AsNoTracking()
            .Where(d => d.IsActive && !d.IsDeleted && d.ManagerUserId.HasValue && candidateIds.Contains(d.ManagerUserId.Value))
            .Select(d => d.Id)
            .ToListAsync(cancellationToken);

        var headDeptIds = await _db.DepartmentMembers
            .AsNoTracking()
            .Where(dm => dm.IsActive && dm.Role == DepartmentMemberRole.Head && candidateIds.Contains(dm.UserId))
            .Select(dm => dm.DepartmentId)
            .ToListAsync(cancellationToken);

        return directDeptIds.Concat(headDeptIds).Distinct().ToList();
    }

    public async Task<RecycleBinSummaryDto> GetDeletedItemsAsync(Guid? managerUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var projectQuery = _db.Projects
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => p.IsDeleted);

        HashSet<Guid>? candidateIds = null;
        List<Guid>? managedDeptIds = null;
        List<Guid>? pmProjectIds = null;

        if (!isAdmin && managerUserId.HasValue)
        {
            candidateIds = await ResolveUserAndEmployeeIdsAsync(managerUserId.Value, cancellationToken);
            managedDeptIds = await GetManagedDepartmentIdsAsync(candidateIds, cancellationToken);
            pmProjectIds = await _db.ProjectMembers
                .AsNoTracking()
                .Where(pm => pm.IsActive && pm.Role == ProjectMemberRole.ProjectManager && candidateIds.Contains(pm.EmployeeId))
                .Select(pm => pm.ProjectId)
                .ToListAsync(cancellationToken);

            projectQuery = projectQuery.Where(p =>
                candidateIds.Contains(p.ManagerId) ||
                managedDeptIds.Contains(p.DepartmentId) ||
                pmProjectIds.Contains(p.Id));
        }

        var deletedProjects = await projectQuery
            .OrderByDescending(p => p.DeletedAt)
            .ToListAsync(cancellationToken);

        var taskQuery = _db.TaskItems
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(t => t.IsDeleted);

        if (!isAdmin && managerUserId.HasValue && candidateIds is not null && managedDeptIds is not null && pmProjectIds is not null)
        {
            var managedProjectIds = await _db.Projects
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(p =>
                    candidateIds.Contains(p.ManagerId) ||
                    managedDeptIds.Contains(p.DepartmentId) ||
                    pmProjectIds.Contains(p.Id))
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
            .IgnoreQueryFilters()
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

    public async Task<bool> CanUserManageProjectAsync(Project project, Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            return false;

        var candidateIds = await ResolveUserAndEmployeeIdsAsync(userId, cancellationToken);
        if (candidateIds.Contains(project.ManagerId))
            return true;

        var isPmMember = await _db.ProjectMembers
            .AsNoTracking()
            .AnyAsync(pm =>
                pm.ProjectId == project.Id &&
                pm.IsActive &&
                pm.Role == ProjectMemberRole.ProjectManager &&
                candidateIds.Contains(pm.EmployeeId),
                cancellationToken);
        if (isPmMember)
            return true;

        var managedDeptIds = await GetManagedDepartmentIdsAsync(candidateIds, cancellationToken);
        return managedDeptIds.Contains(project.DepartmentId);
    }

    public async Task<bool> ActiveProjectCodeExistsAsync(string code, Guid excludeProjectId, CancellationToken cancellationToken = default)
    {
        var normalized = code.Trim().ToLowerInvariant();
        return await _db.Projects
            .AsNoTracking()
            .AnyAsync(p =>
                p.Id != excludeProjectId &&
                !p.IsDeleted &&
                p.Code.ToLower() == normalized,
                cancellationToken);
    }

    public async Task RestoreProjectAsync(Project project, CancellationToken cancellationToken = default)
    {
        project.Restore();
        _db.Projects.Update(project);

        var deletedBoards = await _db.KanbanBoards
            .IgnoreQueryFilters()
            .Where(b => b.ProjectId == project.Id && b.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var board in deletedBoards)
        {
            board.Restore();
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RestoreTaskAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        task.Restore();

        // Nếu cột Kanban cũ của task đã bị xóa, đưa task về cột đầu tiên của bảng Kanban hiện có
        var columnExists = await _db.KanbanColumns
            .AsNoTracking()
            .AnyAsync(c => c.Id == task.ColumnId && c.BoardId == task.BoardId, cancellationToken);

        if (!columnExists)
        {
            var fallbackCol = await _db.KanbanColumns
                .AsNoTracking()
                .Where(c => c.BoardId == task.BoardId)
                .OrderBy(c => c.OrderIndex)
                .FirstOrDefaultAsync(cancellationToken);

            if (fallbackCol is not null)
            {
                var mappedStatus = Domain.Services.TaskStatusMapper.FromColumnType(fallbackCol.ColumnType);
                var statusToUse = mappedStatus.IsSuccess
                    ? mappedStatus.Value
                    : Domain.Enums.TaskManagementEnum.TaskStatus.Todo;
                task.MoveToColumn(fallbackCol.Id, 0, statusToUse);
            }
        }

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

        var boards = await _db.KanbanBoards
            .IgnoreQueryFilters()
            .Where(b => b.ProjectId == project.Id)
            .ToListAsync(cancellationToken);
        var boardIds = boards.Select(b => b.Id).ToList();
        if (boardIds.Count > 0)
        {
            var columns = await _db.KanbanColumns
                .Where(c => boardIds.Contains(c.BoardId))
                .ToListAsync(cancellationToken);
            _db.KanbanColumns.RemoveRange(columns);
        }

        var labels = await _db.Labels
            .IgnoreQueryFilters()
            .Where(l => l.ProjectId == project.Id)
            .ToListAsync(cancellationToken);

        _db.TaskItems.RemoveRange(tasks);
        _db.KanbanBoards.RemoveRange(boards);
        _db.Labels.RemoveRange(labels);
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
        var comments = await _db.TaskComments.IgnoreQueryFilters().Where(c => c.TaskId == taskId).ToListAsync(cancellationToken);
        var attachments = await _db.TaskAttachments.IgnoreQueryFilters().Where(a => a.TaskId == taskId).ToListAsync(cancellationToken);
        var checklists = await _db.Checklists.IgnoreQueryFilters().Include(c => c.Items).Where(c => c.TaskId == taskId).ToListAsync(cancellationToken);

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
