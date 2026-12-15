using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

public sealed record DeletedProjectDto(
    Guid Id,
    string Code,
    string Name,
    DateTime? DeletedAt,
    string? DeletedByName
);

public sealed record DeletedTaskDto(
    Guid Id,
    string Title,
    Guid ProjectId,
    string ProjectName,
    DateTime? DeletedAt,
    string? DeletedByName
);

public sealed record RecycleBinSummaryDto(
    IReadOnlyList<DeletedProjectDto> Projects,
    IReadOnlyList<DeletedTaskDto> Tasks
);

public interface IRecycleBinRepository
{
    Task<RecycleBinSummaryDto> GetDeletedItemsAsync(Guid? managerUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<Project?> GetDeletedProjectByIdAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<TaskItem?> GetDeletedTaskByIdAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<bool> IsParentProjectDeletedAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<bool> CanUserManageProjectAsync(Project project, Guid userId, CancellationToken cancellationToken = default);
    Task<bool> ActiveProjectCodeExistsAsync(string code, Guid excludeProjectId, CancellationToken cancellationToken = default);
    Task RestoreProjectAsync(Project project, CancellationToken cancellationToken = default);
    Task RestoreTaskAsync(TaskItem task, CancellationToken cancellationToken = default);
    Task HardDeleteProjectAsync(Project project, CancellationToken cancellationToken = default);
    Task HardDeleteTaskAsync(TaskItem task, CancellationToken cancellationToken = default);
}
