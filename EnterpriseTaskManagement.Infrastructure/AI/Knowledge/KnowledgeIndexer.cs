using System.Security.Cryptography;
using System.Text;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Entities.AI;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.AI.Knowledge;

public sealed class KnowledgeIndexer : IKnowledgeIndexer
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorSearchRepository _vectorRepository;
    private readonly ILogger<KnowledgeIndexer> _logger;

    public KnowledgeIndexer(
        ApplicationDbContext dbContext,
        IEmbeddingService embeddingService,
        IVectorSearchRepository vectorRepository,
        ILogger<KnowledgeIndexer> logger)
    {
        _dbContext = dbContext;
        _embeddingService = embeddingService;
        _vectorRepository = vectorRepository;
        _logger = logger;
    }

    public async Task IndexTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        try
        {
            var task = await _dbContext.TaskItems
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

            if (task == null || task.IsDeleted || task.IsArchived)
            {
                await DeactivateTaskAsync(taskId, cancellationToken);
                return;
            }

            var project = await _dbContext.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == task.ProjectId, cancellationToken);

            var projectName = project?.Name ?? "Không xác định";
            var projectCode = project?.Code ?? "N/A";

            var content = $"Công việc: {task.Title}\n" +
                          $"Dự án: {projectName} ({projectCode})\n" +
                          $"Mô tả: {task.Description}\n" +
                          $"Trạng thái: {task.Status}\n" +
                          $"Độ ưu tiên: {task.Priority}";

            var contentHash = ComputeSha256(content);

            var existingChunk = await _dbContext.Set<AIKnowledgeChunk>()
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.SourceType == "Task" && c.SourceId == taskId && c.ChunkIndex == 0, cancellationToken);

            if (existingChunk != null && existingChunk.ContentHash == contentHash && existingChunk.IsActive)
            {
                _logger.LogDebug("Task {TaskId} content has not changed. Skipping embedding generation.", taskId);
                return;
            }

            var embedding = await _embeddingService.EmbedDocumentAsync(content, cancellationToken);

            var chunkResult = AIKnowledgeChunk.Create(
                sourceType: "Task",
                sourceId: taskId,
                chunkIndex: 0,
                content: content,
                contentHash: contentHash,
                embeddingModel: _embeddingService.ModelName,
                projectId: task.ProjectId,
                departmentId: project?.DepartmentId,
                metadata: null,
                sourceUpdatedAt: task.UpdatedAt ?? task.CreatedAt);

            if (chunkResult.IsSuccess)
            {
                await _vectorRepository.UpsertChunkAsync(chunkResult.Value!, embedding, cancellationToken);
                _logger.LogInformation("Successfully indexed Task {TaskId} into vector store.", taskId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to index Task {TaskId}", taskId);
        }
    }

    public async Task IndexCommentAsync(Guid commentId, CancellationToken cancellationToken = default)
    {
        try
        {
            var comment = await _dbContext.TaskComments
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == commentId, cancellationToken);

            if (comment == null || comment.IsDeleted)
            {
                await DeactivateCommentAsync(commentId, cancellationToken);
                return;
            }

            var task = await _dbContext.TaskItems
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == comment.TaskId, cancellationToken);

            var taskTitle = task?.Title ?? "N/A";
            var content = $"Bình luận trong công việc '{taskTitle}':\n{comment.Content}";
            var contentHash = ComputeSha256(content);

            var existingChunk = await _dbContext.Set<AIKnowledgeChunk>()
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.SourceType == "Comment" && c.SourceId == commentId && c.ChunkIndex == 0, cancellationToken);

            if (existingChunk != null && existingChunk.ContentHash == contentHash && existingChunk.IsActive)
            {
                return;
            }

            var embedding = await _embeddingService.EmbedDocumentAsync(content, cancellationToken);

            var chunkResult = AIKnowledgeChunk.Create(
                sourceType: "Comment",
                sourceId: commentId,
                chunkIndex: 0,
                content: content,
                contentHash: contentHash,
                embeddingModel: _embeddingService.ModelName,
                projectId: task?.ProjectId,
                departmentId: null,
                metadata: null,
                sourceUpdatedAt: comment.CreatedAt);

            if (chunkResult.IsSuccess)
            {
                await _vectorRepository.UpsertChunkAsync(chunkResult.Value!, embedding, cancellationToken);
                _logger.LogInformation("Successfully indexed Comment {CommentId} into vector store.", commentId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to index Comment {CommentId}", commentId);
        }
    }

    public async Task IndexProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        try
        {
            var project = await _dbContext.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

            if (project == null || project.IsDeleted)
            {
                await DeactivateProjectAsync(projectId, cancellationToken);
                return;
            }

            var content = $"Dự án: {project.Name} ({project.Code})\n" +
                          $"Mô tả: {project.Description}\n" +
                          $"Trạng thái: {project.Status}\n" +
                          $"Mức độ ưu tiên: {project.Priority}";

            var contentHash = ComputeSha256(content);

            var existingChunk = await _dbContext.Set<AIKnowledgeChunk>()
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.SourceType == "Project" && c.SourceId == projectId && c.ChunkIndex == 0, cancellationToken);

            if (existingChunk != null && existingChunk.ContentHash == contentHash && existingChunk.IsActive)
            {
                return;
            }

            var embedding = await _embeddingService.EmbedDocumentAsync(content, cancellationToken);

            var chunkResult = AIKnowledgeChunk.Create(
                sourceType: "Project",
                sourceId: projectId,
                chunkIndex: 0,
                content: content,
                contentHash: contentHash,
                embeddingModel: _embeddingService.ModelName,
                projectId: project.Id,
                departmentId: project.DepartmentId,
                metadata: null,
                sourceUpdatedAt: project.UpdatedAt ?? project.CreatedAt);

            if (chunkResult.IsSuccess)
            {
                await _vectorRepository.UpsertChunkAsync(chunkResult.Value!, embedding, cancellationToken);
                _logger.LogInformation("Successfully indexed Project {ProjectId} into vector store.", projectId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to index Project {ProjectId}", projectId);
        }
    }

    public Task DeactivateTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        return _vectorRepository.DeactivateChunksAsync("Task", taskId, cancellationToken);
    }

    public Task DeactivateCommentAsync(Guid commentId, CancellationToken cancellationToken = default)
    {
        return _vectorRepository.DeactivateChunksAsync("Comment", commentId, cancellationToken);
    }

    public Task DeactivateProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return _vectorRepository.DeactivateChunksAsync("Project", projectId, cancellationToken);
    }

    private static string ComputeSha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

