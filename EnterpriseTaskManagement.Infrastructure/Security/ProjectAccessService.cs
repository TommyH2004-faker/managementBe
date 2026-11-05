using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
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
