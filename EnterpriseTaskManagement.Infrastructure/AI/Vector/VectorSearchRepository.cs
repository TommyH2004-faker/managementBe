using System.Data;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Entities.AI;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;

namespace EnterpriseTaskManagement.Infrastructure.AI.Vector;

public sealed class VectorSearchRepository : IVectorSearchRepository
{
    private readonly ApplicationDbContext _context;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ILogger<VectorSearchRepository> _logger;

    public VectorSearchRepository(
        ApplicationDbContext context,
        IProjectAccessService projectAccessService,
        ILogger<VectorSearchRepository> logger)
    {
        _context = context;
        _projectAccessService = projectAccessService;
        _logger = logger;
    }

    public async Task<List<VectorSearchResult>> SearchAsync(
        float[] queryEmbedding,
        Guid[]? allowedProjectIds,
        int topK = 5,
        string? sourceType = null,
        CancellationToken cancellationToken = default)
    {
        var rawMatches = new List<(Guid ChunkId, string SourceType, Guid SourceId, string Content, float[]? Embedding)>();

        try
        {
            // 1. Phân quyền: Lấy danh sách Project ID người dùng được phép xem
            if (allowedProjectIds == null || allowedProjectIds.Length == 0)
            {
                allowedProjectIds = await _projectAccessService
                    .ApplyScope(_context.Projects)
                    .Select(p => p.Id)
                    .ToArrayAsync(cancellationToken);
            }

            var conn = (NpgsqlConnection)_context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync(cancellationToken);
            }

            using var cmd = conn.CreateCommand();

            var projectFilterSql = allowedProjectIds.Length > 0
                ? @"AND (""ProjectId"" = ANY(@allowedProjectIds) OR ""ProjectId"" IS NULL)"
                : @"AND ""ProjectId"" IS NULL";

            var sourceFilterSql = !string.IsNullOrWhiteSpace(sourceType)
                ? @"AND ""SourceType"" = @sourceType"
                : "";

            cmd.CommandText = $@"
                SELECT ""Id"", ""SourceType"", ""SourceId"", ""Content"", embedding
                FROM ""AIKnowledgeChunks""
                WHERE ""IsActive"" = true
                  {projectFilterSql}
                  {sourceFilterSql}
                LIMIT 500;";

            cmd.Parameters.Add(new NpgsqlParameter("allowedProjectIds", allowedProjectIds));
            if (!string.IsNullOrWhiteSpace(sourceType))
            {
                cmd.Parameters.Add(new NpgsqlParameter("sourceType", sourceType));
            }

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var chunkId = reader.GetGuid(0);
                var srcType = reader.GetString(1);
                var srcId = reader.GetGuid(2);
                var content = reader.GetString(3);
                var embedding = reader.IsDBNull(4) ? null : (float[])reader.GetValue(4);

                rawMatches.Add((chunkId, srcType, srcId, content, embedding));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve knowledge chunks for vector search.");
        }

        // 2. Tính toán Cosine Similarity trong bộ nhớ
        var scored = rawMatches
            .Where(m => m.Embedding != null && m.Embedding.Length > 0)
            .Select(m => new VectorSearchResult(
                m.ChunkId,
                m.SourceType,
                m.SourceId,
                m.Content,
                Score: CosineSimilarity(queryEmbedding, m.Embedding!)))
            .OrderByDescending(r => r.Score)
            .Take(topK)
            .ToList();

        return scored;
    }

    public async Task UpsertChunkAsync(AIKnowledgeChunk chunk, float[] embedding, CancellationToken cancellationToken = default)
    {
        try
        {
            var conn = (NpgsqlConnection)_context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync(cancellationToken);
            }

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO ""AIKnowledgeChunks"" 
                (""Id"", ""SourceType"", ""SourceId"", ""ChunkIndex"", ""Content"", ""ContentHash"", ""EmbeddingModel"", 
                 ""ProjectId"", ""DepartmentId"", ""IsActive"", ""Metadata"", ""SourceUpdatedAt"", ""CreatedAt"", ""UpdatedAt"", embedding)
                VALUES 
                (@id, @sourceType, @sourceId, @chunkIndex, @content, @contentHash, @embeddingModel, 
                 @projectId, @departmentId, @isActive, @metadata, @sourceUpdatedAt, @createdAt, @updatedAt, @embedding)
                ON CONFLICT (""SourceType"", ""SourceId"", ""ChunkIndex"")
                DO UPDATE SET
                    ""Content"" = EXCLUDED.""Content"",
                    ""ContentHash"" = EXCLUDED.""ContentHash"",
                    ""EmbeddingModel"" = EXCLUDED.""EmbeddingModel"",
                    ""ProjectId"" = EXCLUDED.""ProjectId"",
                    ""DepartmentId"" = EXCLUDED.""DepartmentId"",
                    ""IsActive"" = EXCLUDED.""IsActive"",
                    ""Metadata"" = EXCLUDED.""Metadata"",
                    ""SourceUpdatedAt"" = EXCLUDED.""SourceUpdatedAt"",
                    ""UpdatedAt"" = EXCLUDED.""UpdatedAt"",
                    embedding = EXCLUDED.embedding;";

            cmd.Parameters.Add(new NpgsqlParameter("id", chunk.Id));
            cmd.Parameters.Add(new NpgsqlParameter("sourceType", chunk.SourceType));
            cmd.Parameters.Add(new NpgsqlParameter("sourceId", chunk.SourceId));
            cmd.Parameters.Add(new NpgsqlParameter("chunkIndex", chunk.ChunkIndex));
            cmd.Parameters.Add(new NpgsqlParameter("content", chunk.Content));
            cmd.Parameters.Add(new NpgsqlParameter("contentHash", chunk.ContentHash));
            cmd.Parameters.Add(new NpgsqlParameter("embeddingModel", chunk.EmbeddingModel));
            cmd.Parameters.Add(new NpgsqlParameter("projectId", (object?)chunk.ProjectId ?? DBNull.Value));
            cmd.Parameters.Add(new NpgsqlParameter("departmentId", (object?)chunk.DepartmentId ?? DBNull.Value));
            cmd.Parameters.Add(new NpgsqlParameter("isActive", chunk.IsActive));
            cmd.Parameters.Add(new NpgsqlParameter("metadata", (object?)chunk.Metadata ?? DBNull.Value));
            cmd.Parameters.Add(new NpgsqlParameter("sourceUpdatedAt", chunk.SourceUpdatedAt));
            cmd.Parameters.Add(new NpgsqlParameter("createdAt", chunk.CreatedAt));
            cmd.Parameters.Add(new NpgsqlParameter("updatedAt", chunk.UpdatedAt));

            var embedParam = new NpgsqlParameter("embedding", NpgsqlDbType.Array | NpgsqlDbType.Real)
            {
                Value = embedding
            };
            cmd.Parameters.Add(embedParam);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upsert knowledge chunk for {SourceType} {SourceId}", chunk.SourceType, chunk.SourceId);
            throw;
        }
    }

    public async Task DeactivateChunksAsync(string sourceType, Guid sourceId, CancellationToken cancellationToken = default)
    {
        try
        {
            var conn = (NpgsqlConnection)_context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync(cancellationToken);
            }

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                UPDATE ""AIKnowledgeChunks""
                SET ""IsActive"" = false, ""UpdatedAt"" = @now
                WHERE ""SourceType"" = @sourceType AND ""SourceId"" = @sourceId;";

            cmd.Parameters.Add(new NpgsqlParameter("sourceType", sourceType));
            cmd.Parameters.Add(new NpgsqlParameter("sourceId", sourceId));
            cmd.Parameters.Add(new NpgsqlParameter("now", DateTime.UtcNow));

            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to deactivate chunks for {SourceType} {SourceId}", sourceType, sourceId);
            throw;
        }
    }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length == 0 || b.Length == 0) return 0;
        var minLen = Math.Min(a.Length, b.Length);
        double dot = 0.0;
        double normA = 0.0;
        double normB = 0.0;

        for (int i = 0; i < minLen; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        var denom = Math.Sqrt(normA) * Math.Sqrt(normB);
        return denom <= 0 ? 0 : dot / denom;
    }
}
