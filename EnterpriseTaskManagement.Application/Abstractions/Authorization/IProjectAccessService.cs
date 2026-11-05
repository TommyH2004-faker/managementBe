using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

namespace EnterpriseTaskManagement.Application.Abstractions.Authorization;

public enum ProjectAction
{
    View,
    Create,
    Update,
    Delete,
    ChangeStatus,
    ManageMembers
}

public interface IProjectAccessService
{
    IQueryable<Project> ApplyScope(IQueryable<Project> query);

    Task<bool> CanAccessAsync(
        Guid projectId,
        ProjectAction action,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetTaskProjectIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<bool> CanWriteAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}
