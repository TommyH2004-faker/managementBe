using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IProjectInvitationRepository
{
    Task AddAsync(ProjectInvitation invitation, CancellationToken cancellationToken = default);
    Task<ProjectInvitation?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);
    Task UpdateAsync(ProjectInvitation invitation, CancellationToken cancellationToken = default);
}
