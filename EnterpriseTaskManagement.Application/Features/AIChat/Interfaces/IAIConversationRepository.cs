using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Domain.Entities.AI;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

/// <summary>
/// Quản lý dữ liệu hội thoại AI và lịch sử tin nhắn.
/// </summary>
public interface IAIConversationRepository
{
    Task<AIConversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<AIConversation>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<ConversationDto>> GetSummariesByUserIdAsync(
        Guid userId,
        string? search = null,
        CancellationToken cancellationToken = default);
    Task AddAsync(AIConversation conversation, CancellationToken cancellationToken = default);
    Task<List<AIChatMessage>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken cancellationToken = default);
    Task AddMessageAsync(AIChatMessage message, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

