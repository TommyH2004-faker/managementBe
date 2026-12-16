using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Entities.AI;

namespace EnterpriseTaskManagement.Tests.TestInfrastructure;

/// <summary>
/// Giả lập Gemini LLM khi chạy test để không gọi ra mạng ngoài và không tốn chi phí token.
/// </summary>
internal sealed class FakeGeminiChatService : IGeminiChatService
{
    public Task<RouterResult> RouteAsync(
        string userMessage,
        List<GeminiMessage> history,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new RouterResult("DIRECT", new List<ToolCall>()));

    public Task<string> GenerateAnswerAsync(
        string systemPrompt,
        string contextBlock,
        List<GeminiMessage> history,
        string userMessage,
        CancellationToken cancellationToken = default)
        => Task.FromResult($"[Mock AI] {userMessage}");

    public Task<AIQueryPlan?> GenerateQueryPlanAsync(
        string userMessage,
        string schemaJson,
        List<GeminiMessage> history,
        CancellationToken cancellationToken = default)
        => Task.FromResult<AIQueryPlan?>(null);
}

internal sealed class FakeEmbeddingService : IEmbeddingService
{
    public int Dimensions => 768;
    public string ModelName => "mock-embedding";

    public Task<float[]> EmbedQueryAsync(string text, CancellationToken cancellationToken = default)
        => Task.FromResult(new float[Dimensions]);

    public Task<float[]> EmbedDocumentAsync(string text, CancellationToken cancellationToken = default)
        => Task.FromResult(new float[Dimensions]);
}

internal sealed class FakeVectorSearchRepository : IVectorSearchRepository
{
    public Task<List<VectorSearchResult>> SearchAsync(
        float[] queryEmbedding,
        Guid[]? allowedProjectIds,
        int topK = 5,
        string? sourceType = null,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new List<VectorSearchResult>());

    public Task UpsertChunkAsync(AIKnowledgeChunk chunk, float[] embedding, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeactivateChunksAsync(string sourceType, Guid sourceId, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
