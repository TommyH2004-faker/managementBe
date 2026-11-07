namespace EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

/// <summary>
/// Service chịu trách nhiệm chuẩn hóa văn bản, tính hash và sinh vector cho các thực thể.
/// </summary>
public interface IKnowledgeIndexer
{
    Task IndexTaskAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task IndexCommentAsync(Guid commentId, CancellationToken cancellationToken = default);
    Task IndexProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task DeactivateTaskAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task DeactivateCommentAsync(Guid commentId, CancellationToken cancellationToken = default);
    Task DeactivateProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}

