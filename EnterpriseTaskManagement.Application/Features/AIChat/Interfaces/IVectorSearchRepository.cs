using EnterpriseTaskManagement.Domain.Entities.AI;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

public sealed record VectorSearchResult(
    Guid ChunkId,
    string SourceType,
    Guid SourceId,
    string Content,
    double Score);

/// <summary>
/// Quản lý tìm kiếm tương đồng vector và lưu trữ chunks trong pgvector.
/// </summary>
public interface IVectorSearchRepository
{
    /// <summary>
    /// Tìm kiếm cosine similarity, áp dụng bảo mật phân quyền theo ProjectIds ngay trong query.
    /// </summary>
    Task<List<VectorSearchResult>> SearchAsync(
        float[] queryEmbedding,
        Guid[]? allowedProjectIds,
        int topK = 5,
        string? sourceType = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Upsert chunk và embedding tương ứng.
    /// </summary>
    Task UpsertChunkAsync(AIKnowledgeChunk chunk, float[] embedding, CancellationToken cancellationToken = default);

    /// <summary>
    /// Vô hiệu hóa chunk khi tài nguyên gốc bị xóa.
    /// </summary>
    Task DeactivateChunksAsync(string sourceType, Guid sourceId, CancellationToken cancellationToken = default);
}

