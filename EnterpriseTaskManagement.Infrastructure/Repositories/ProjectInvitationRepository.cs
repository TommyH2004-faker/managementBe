using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public class ProjectInvitationRepository : IProjectInvitationRepository
{
    private readonly ApplicationDbContext _context;

    public ProjectInvitationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(ProjectInvitation invitation, CancellationToken cancellationToken = default)
    {
        await _context.ProjectInvitations.AddAsync(invitation, cancellationToken);
    }

    public async Task<ProjectInvitation?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        return await _context.ProjectInvitations
            .FirstOrDefaultAsync(pi => pi.Token == token, cancellationToken);
    }

    public Task UpdateAsync(ProjectInvitation invitation, CancellationToken cancellationToken = default)
    {
        _context.ProjectInvitations.Update(invitation);
        return Task.CompletedTask;
    }
}
