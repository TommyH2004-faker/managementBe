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
            !project.IsDeleted &&
            (_db.EmployeeProfiles.Any(employee =>
                employee.IsActive &&
                employee.Id == project.ManagerId &&
                (employee.UserId == userId.Value ||
                 (employeeId.HasValue && employee.Id == employeeId.Value))) ||
             (employeeId.HasValue && project.ManagerId == employeeId.Value) ||
             project.ManagerId == userId.Value ||
             ((_db.Departments.Any(dept =>
                dept.Id == project.DepartmentId &&
                dept.IsActive &&
                dept.ManagerUserId.HasValue &&
                (dept.ManagerUserId.Value == userId.Value ||
                 (employeeId.HasValue && dept.ManagerUserId.Value == employeeId.Value))) ||
               _db.DepartmentMembers.Any(dm =>
                dm.DepartmentId == project.DepartmentId &&
                dm.IsActive &&
                dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head &&
                dm.UserId == userId.Value)) &&
              !_db.ProjectMembers.Any(removedMember =>
                removedMember.ProjectId == project.Id &&
                !removedMember.IsActive &&
                (removedMember.EmployeeId == userId.Value ||
                 (employeeId.HasValue && removedMember.EmployeeId == employeeId.Value) ||
                 _db.EmployeeProfiles.Any(ep =>
                    ep.Id == removedMember.EmployeeId &&
                    (ep.UserId == userId.Value ||
                     (employeeId.HasValue && ep.Id == employeeId.Value)))))) ||
             _db.ProjectMembers.Any(member =>
                member.ProjectId == project.Id &&
                member.IsActive &&
                (member.EmployeeId == userId.Value ||
                 (employeeId.HasValue && member.EmployeeId == employeeId.Value) ||
                 _db.EmployeeProfiles.Any(employee =>
                    employee.Id == member.EmployeeId &&
                    employee.IsActive &&
                    (employee.UserId == userId.Value ||
                     (employeeId.HasValue && employee.Id == employeeId.Value)))))));
            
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

    public async Task<bool> IsProjectManagerAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty || userId == Guid.Empty)
            return false;

        var employeeProfile = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && (e.UserId == userId || e.Id == userId))
            .Select(e => new { e.Id, e.UserId, e.DepartmentId, e.PositionId })
            .FirstOrDefaultAsync(cancellationToken);

        var candidateIds = new HashSet<Guid> { userId };
        if (employeeProfile is not null)
        {
            candidateIds.Add(employeeProfile.Id);
            if (employeeProfile.UserId != Guid.Empty)
                candidateIds.Add(employeeProfile.UserId);
        }

        var projectInfo = await _db.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId && !p.IsDeleted)
            .Select(p => new { p.ManagerId, p.DepartmentId })
            .FirstOrDefaultAsync(cancellationToken);

        if (projectInfo is null)
            return false;

        if (candidateIds.Contains(projectInfo.ManagerId))
            return true;

        var isProjectMemberManager = await _db.ProjectMembers
            .AsNoTracking()
            .AnyAsync(pm =>
                pm.ProjectId == projectId &&
                pm.IsActive &&
                pm.Role == Domain.Enums.ProjectManagementEnum.ProjectMemberRole.ProjectManager &&
                candidateIds.Contains(pm.EmployeeId),
                cancellationToken);

        if (isProjectMemberManager)
            return true;

        // Trưởng phòng chủ quản của phòng ban sở hữu dự án (nếu chưa bị gỡ khỏi dự án) có quyền quản lý & phê duyệt dự án của phòng ban mình
        if (projectInfo.DepartmentId != Guid.Empty)
        {
            var wasExplicitlyRemoved = await _db.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm =>
                    pm.ProjectId == projectId &&
                    !pm.IsActive &&
                    candidateIds.Contains(pm.EmployeeId),
                    cancellationToken);

            if (wasExplicitlyRemoved)
                return false;

            var dept = await _db.Departments
                .AsNoTracking()
                .Where(d => d.Id == projectInfo.DepartmentId && d.IsActive)
                .Select(d => new { d.Id, d.ManagerUserId })
                .FirstOrDefaultAsync(cancellationToken);

            if (dept is not null)
            {
                if (dept.ManagerUserId.HasValue && candidateIds.Contains(dept.ManagerUserId.Value))
                    return true;

                var isDeptHead = await _db.DepartmentMembers
                    .AsNoTracking()
                    .AnyAsync(dm =>
                        dm.DepartmentId == dept.Id &&
                        dm.IsActive &&
                        dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head &&
                        candidateIds.Contains(dm.UserId),
                        cancellationToken);

                if (isDeptHead)
                    return true;

                if (!dept.ManagerUserId.HasValue &&
                    employeeProfile is not null &&
                    employeeProfile.DepartmentId == dept.Id &&
                    employeeProfile.PositionId != Guid.Empty)
                {
                    var pos = await _db.Positions
                        .AsNoTracking()
                        .Where(p => p.Id == employeeProfile.PositionId && p.IsActive)
                        .Select(p => new { p.Code, p.Name })
                        .FirstOrDefaultAsync(cancellationToken);

                    if (pos is not null &&
                        Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(pos.Code, pos.Name))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public async Task<bool> IsMemberOrManagerAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty || userId == Guid.Empty)
            return false;

        if (await IsProjectManagerAsync(projectId, userId, cancellationToken))
            return true;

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
