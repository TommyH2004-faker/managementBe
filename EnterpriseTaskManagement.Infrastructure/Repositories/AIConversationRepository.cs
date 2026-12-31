using System.Text.RegularExpressions;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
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

    public async Task<List<ConversationDto>> GetSummariesByUserIdAsync(
        Guid userId,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var conversations = await _dbContext.Set<AIConversation>()
            .AsNoTracking()
            .Where(c => c.UserId == userId && c.IsActive)
            .OrderByDescending(c => c.LastMessageAt ?? c.CreatedAt)
            .ToListAsync(cancellationToken);

        if (conversations.Count == 0)
            return new List<ConversationDto>();

        var convIds = conversations.Select(c => c.Id).ToList();

        var messages = await _dbContext.Set<AIChatMessage>()
            .AsNoTracking()
            .Where(m => convIds.Contains(m.ConversationId))
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new
            {
                m.ConversationId,
                m.Role,
                m.Content,
                m.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var statsByConv = messages
            .GroupBy(m => m.ConversationId)
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    var ordered = g.OrderByDescending(x => x.CreatedAt).ToList();
                    var latest = ordered.First();
                    return (
                        Count: ordered.Count,
                        LastPreview: BuildPreview(latest.Content, 110),
                        LastRole: latest.Role,
                        AllContents: ordered.Select(x => x.Content).ToList()
                    );
                });

        var normalizedSearch = search?.Trim();
        var hasSearch = !string.IsNullOrWhiteSpace(normalizedSearch);

        var result = new List<ConversationDto>(conversations.Count);
        foreach (var conv in conversations)
        {
            var hasStats = statsByConv.TryGetValue(conv.Id, out var stat);

            if (hasSearch)
            {
                var matchesTitle = conv.Title.Contains(normalizedSearch!, StringComparison.OrdinalIgnoreCase);
                var matchesMessage = hasStats && stat.AllContents.Any(
                    content => content.Contains(normalizedSearch!, StringComparison.OrdinalIgnoreCase));

                if (!matchesTitle && !matchesMessage)
                    continue;
            }

            result.Add(new ConversationDto(
                conv.Id,
                conv.Title,
                conv.LastMessageAt,
                conv.CreatedAt,
                hasStats ? stat.Count : 0,
                hasStats ? stat.LastPreview : null,
                hasStats ? stat.LastRole : null));
        }

        return result;
    }

    public async Task AddAsync(AIConversation conversation, CancellationToken cancellationToken = default)
    {
        await _dbContext.Set<AIConversation>().AddAsync(conversation, cancellationToken);
    }

    public async Task<List<AIChatMessage>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken cancellationToken = default)
    {
        var safeLimit = Math.Clamp(limit, 1, 500);
        var latest = await _dbContext.Set<AIChatMessage>()
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Take(safeLimit)
            .ToListAsync(cancellationToken);

        latest.Reverse();
        return latest;
    }

    public async Task AddMessageAsync(AIChatMessage message, CancellationToken cancellationToken = default)
    {
        await _dbContext.Set<AIChatMessage>().AddAsync(message, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string BuildPreview(string? raw, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var collapsed = Regex.Replace(raw, @"\s+", " ").Trim();
        collapsed = collapsed.Replace("**", string.Empty).Replace("__", string.Empty).Replace("`", string.Empty);

        if (collapsed.Length <= maxLength)
            return collapsed;

        return $"{collapsed[..(maxLength - 1)].TrimEnd()}…";
    }
}
