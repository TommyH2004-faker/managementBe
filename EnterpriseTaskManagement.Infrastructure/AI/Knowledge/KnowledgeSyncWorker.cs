using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Entities.AI;
using EnterpriseTaskManagement.Infrastructure.AI.Gemini;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.Infrastructure.AI.Knowledge;

/// <summary>
/// Background Worker chạy ngầm đồng bộ tri thức định kỳ và backfill dữ liệu vào vector database.
/// </summary>
public sealed class KnowledgeSyncWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly GeminiSettings _settings;
    private readonly ILogger<KnowledgeSyncWorker> _logger;

    public KnowledgeSyncWorker(
        IServiceProvider serviceProvider,
        IOptions<GeminiSettings> options,
        ILogger<KnowledgeSyncWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _settings = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AI KnowledgeSyncWorker started.");

        // Chờ 10 giây ban đầu để ứng dụng khởi động hoàn tất
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SyncUnindexedEntitiesAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error occurred during AI knowledge synchronization cycle.");
            }

            // Chu kỳ đồng bộ tiếp theo sau 30 giây
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }

        _logger.LogInformation("AI KnowledgeSyncWorker stopped.");
    }

    private async Task SyncUnindexedEntitiesAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var indexer = scope.ServiceProvider.GetRequiredService<IKnowledgeIndexer>();

        // 1. Quét tối đa 10 TaskItems chưa được đánh index hoặc đã cập nhật sau khi đánh index
        var indexedTaskDict = await dbContext.Set<AIKnowledgeChunk>()
            .Where(c => c.SourceType == "Task" && c.ChunkIndex == 0)
            .Select(c => new { c.SourceId, c.SourceUpdatedAt })
            .ToDictionaryAsync(c => c.SourceId, c => c.SourceUpdatedAt, stoppingToken);

        var tasksToIndex = await dbContext.TaskItems
            .Where(t => !t.IsDeleted && !t.IsArchived)
            .OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt)
            .Take(50)
            .Select(t => new { t.Id, UpdatedAt = t.UpdatedAt ?? t.CreatedAt })
            .ToListAsync(stoppingToken);

        var pendingTasks = tasksToIndex
            .Where(t => !indexedTaskDict.TryGetValue(t.Id, out var indexedAt) || t.UpdatedAt > indexedAt)
            .Take(10)
            .ToList();

        foreach (var task in pendingTasks)
        {
            if (stoppingToken.IsCancellationRequested) break;
            await indexer.IndexTaskAsync(task.Id, stoppingToken);
            await Task.Delay(300, stoppingToken); // Throttle API call
        }

        // 2. Quét tối đa 5 Projects chưa được đánh index
        var indexedProjIds = await dbContext.Set<AIKnowledgeChunk>()
            .Where(c => c.SourceType == "Project" && c.ChunkIndex == 0)
            .Select(c => c.SourceId)
            .ToListAsync(stoppingToken);

        var pendingProjects = await dbContext.Projects
            .Where(p => !p.IsDeleted && !indexedProjIds.Contains(p.Id))
            .Take(5)
            .Select(p => p.Id)
            .ToListAsync(stoppingToken);

        foreach (var projId in pendingProjects)
        {
            if (stoppingToken.IsCancellationRequested) break;
            await indexer.IndexProjectAsync(projId, stoppingToken);
            await Task.Delay(300, stoppingToken);
        }
    }
}

