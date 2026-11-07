using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Entities.AI;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class AIConversationRepository : IAIConversationRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AIConversationRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<AIConversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Set<AIConversation>()
            .FirstOrDefaultAsync(c => c.Id == id && c.IsActive, cancellationToken);
    }

    public Task<List<AIConversation>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Set<AIConversation>()
            .Where(c => c.UserId == userId && c.IsActive)
            .OrderByDescending(c => c.LastMessageAt ?? c.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(AIConversation conversation, CancellationToken cancellationToken = default)
    {
        await _dbContext.Set<AIConversation>().AddAsync(conversation, cancellationToken);
    }

    public Task<List<AIChatMessage>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken cancellationToken = default)
    {
        return _dbContext.Set<AIChatMessage>()
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task AddMessageAsync(AIChatMessage message, CancellationToken cancellationToken = default)
    {
        await _dbContext.Set<AIChatMessage>().AddAsync(message, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}

