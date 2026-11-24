using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Security;

public sealed class ProjectAccessService : IProjectAccessService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public ProjectAccessService(
        ApplicationDbContext db,
        ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public IQueryable<Project> ApplyScope(IQueryable<Project> query)
    {
        if (_currentUser.IsAdmin)
            return query;

        var userId = _currentUser.UserId;
        var employeeId = _currentUser.EmployeeId;

        if (!userId.HasValue)
            return query.Where(_ => false);

        return query.Where(project =>
            _db.Departments.Any(department =>
                department.Id == project.DepartmentId &&
                department.IsActive &&
                (department.ManagerUserId == userId.Value ||
                 (employeeId.HasValue && department.ManagerUserId == employeeId.Value) ||
                 _db.EmployeeProfiles.Any(employee =>
                    employee.IsActive &&
                    employee.Id == department.ManagerUserId &&
                    employee.UserId == userId.Value))) ||
            _db.EmployeeProfiles.Any(employee =>
                employee.IsActive &&
                employee.Id == project.ManagerId &&
                (employee.UserId == userId.Value ||
                 (employeeId.HasValue && employee.Id == employeeId.Value))) ||
            (employeeId.HasValue && project.ManagerId == employeeId.Value) ||
            project.ManagerId == userId.Value ||
            _db.ProjectMembers.Any(member =>
                member.ProjectId == project.Id &&
                member.IsActive &&
                (member.EmployeeId == userId.Value ||
                 (employeeId.HasValue && member.EmployeeId == employeeId.Value) ||
                 _db.EmployeeProfiles.Any(employee =>
                    employee.Id == member.EmployeeId &&
                    employee.IsActive &&
                    (employee.UserId == userId.Value ||
                     (employeeId.HasValue && employee.Id == employeeId.Value))))));
            
    }

    public Task<bool> CanAccessAsync(
        Guid projectId,
        ProjectAction action,
        CancellationToken cancellationToken = default)
    {
        return ApplyScope(_db.Projects)
            .AsNoTracking()
            .AnyAsync(project => project.Id == projectId, cancellationToken);
    }

    public async Task<Result> EnsureMemberOrManagerAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty || userId == Guid.Empty)
        {
            return Result.Failure(new Error(
                "Project.NotMember",
                "Bạn không phải là thành viên hoặc Quản lý của dự án này nên không có quyền thực hiện thao tác.",
                ErrorType.Forbidden));
        }

        if (_currentUser.IsAdmin && _currentUser.UserId == userId)
            return Result.Success();

        var isParticipant = await IsMemberOrManagerAsync(projectId, userId, cancellationToken);
        if (!isParticipant)
        {
            return Result.Failure(new Error(
                "Project.NotMember",
                "Bạn không phải là thành viên hoặc Quản lý của dự án này nên không có quyền thực hiện thao tác.",
                ErrorType.Forbidden));
        }

        return Result.Success();
    }

    public async Task<bool> IsMemberOrManagerAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty || userId == Guid.Empty)
            return false;

        var employeeProfileId = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && (e.UserId == userId || e.Id == userId))
            .Select(e => new { e.Id, e.UserId })
            .FirstOrDefaultAsync(cancellationToken);

        var candidateIds = new HashSet<Guid> { userId };
        if (employeeProfileId is not null)
        {
            candidateIds.Add(employeeProfileId.Id);
            if (employeeProfileId.UserId != Guid.Empty)
                candidateIds.Add(employeeProfileId.UserId);
        }

        var isManager = await _db.Projects
            .AsNoTracking()
            .AnyAsync(p => p.Id == projectId && !p.IsDeleted && candidateIds.Contains(p.ManagerId), cancellationToken);

        if (isManager)
            return true;

        return await _db.ProjectMembers
            .AsNoTracking()
            .AnyAsync(pm =>
                pm.ProjectId == projectId &&
                pm.IsActive &&
                candidateIds.Contains(pm.EmployeeId),
                cancellationToken);
    }

    public async Task<Guid?> GetTaskProjectIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .AsNoTracking()
            .Where(task => task.Id == taskId)
            .Select(task => (Guid?)task.ProjectId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetAttachmentProjectIdAsync(
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from att in _db.TaskAttachments.AsNoTracking()
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on att.TaskId equals task.Id
            where att.Id == attachmentId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetChecklistProjectIdAsync(
        Guid checklistId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from cl in _db.Checklists.AsNoTracking()
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on cl.TaskId equals task.Id
            where cl.Id == checklistId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetChecklistItemProjectIdAsync(
        Guid checklistItemId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from item in _db.ChecklistItems.AsNoTracking()
            join cl in _db.Checklists.AsNoTracking() on item.ChecklistId equals cl.Id
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on cl.TaskId equals task.Id
            where item.Id == checklistItemId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetCommentProjectIdAsync(
        Guid commentId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from cm in _db.TaskComments.AsNoTracking()
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on cm.TaskId equals task.Id
            where cm.Id == commentId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetLabelProjectIdAsync(
        Guid labelId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Labels
            .AsNoTracking()
            .Where(l => l.Id == labelId)
            .Select(l => (Guid?)l.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetDependencyProjectIdAsync(
        Guid dependencyId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from dep in _db.TaskDependencies.AsNoTracking()
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on dep.SuccessorTaskId equals task.Id
            where dep.Id == dependencyId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> GetWorkLogProjectIdAsync(
        Guid workLogId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from wl in _db.WorkLogs.AsNoTracking()
            join task in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on wl.TaskId equals task.Id
            where wl.Id == workLogId
            select (Guid?)task.ProjectId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> CanWriteAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return ApplyScope(_db.Projects)
            .AsNoTracking()
            .AnyAsync(project =>
                project.Id == projectId &&
                (project.Status ==
                    Domain.Enums.ProjectManagementEnum.ProjectStatus.Planning ||
                 project.Status ==
                    Domain.Enums.ProjectManagementEnum.ProjectStatus.Active),
                cancellationToken);
    }
}
