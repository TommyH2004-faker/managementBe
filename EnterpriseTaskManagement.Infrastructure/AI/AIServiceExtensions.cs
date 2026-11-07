
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Features.AIChat.Services;
using EnterpriseTaskManagement.Infrastructure.AI.DataQuery;
using EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;
using EnterpriseTaskManagement.Infrastructure.AI.Gemini;
using EnterpriseTaskManagement.Infrastructure.AI.Knowledge;
using EnterpriseTaskManagement.Infrastructure.AI.Vector;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseTaskManagement.Infrastructure.AI;

public static class AIServiceExtensions
{
    public static IServiceCollection AddAIServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. Cấu hình Gemini Settings
        services.Configure<GeminiSettings>(
            configuration.GetSection("AI:Gemini"));

        // 2. HTTP Clients cho AI
        services.AddHttpClient<IGeminiChatService, GeminiChatService>(
            client =>
            {
                client.Timeout = TimeSpan.FromSeconds(60);
            });

        services.AddHttpClient<IEmbeddingService, GeminiEmbeddingService>(
            client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            });

        // 3. Vector Repository & Data Services
        services.AddScoped<IVectorSearchRepository, VectorSearchRepository>();
        services.AddScoped<IAIDataQueryService, AIDataQueryService>();
        services.AddScoped<IKnowledgeIndexer, KnowledgeIndexer>();
        services.AddScoped<IAIConversationRepository, AIConversationRepository>();

        // 4. Đăng ký các công cụ SQL (Tools)
        services.AddScoped<ITool, GetMyTasksTool>();
        services.AddScoped<ITool, GetOverdueTasksTool>();
        services.AddScoped<ITool, GetTasksByStatusTool>();
        services.AddScoped<ITool, GetProjectProgressTool>();
        services.AddScoped<ITool, GetEmployeeWorkloadTool>();
        services.AddScoped<ITool, GetProjectTasksTool>();
        services.AddScoped<ITool, SearchRelatedTasksTool>();
        services.AddScoped<ITool, SearchProjectKnowledgeTool>();

        // 5. AI Query Plan & Schema
        services.AddSingleton<AIQueryPlanValidator>();

        services.AddSingleton<IAISchemaProvider, AISchemaProvider>();

        services.AddScoped<IAIQueryPlanGenerator, AIQueryPlanGenerator>();

        // 6. Data Scope
        services.AddScoped<IAIDataScopeResolver, AIDataScopeResolver>();

        // 7. Dynamic SQL
        services.AddScoped<AIDynamicSqlGenerator>();
        services.AddScoped<AIDynamicSqlExecutor>();
        services.AddScoped<IAIDynamicQueryService, AIDynamicQueryService>();

        // 8. AI Application Services
        services.AddScoped<AIQueryRouter>();
        services.AddScoped<AIContextBuilder>();
        services.AddScoped<AIPromptBuilder>();
        services.AddScoped<AIEntityResolver>();

        // 9. Background Worker đồng bộ vector tri thức
        services.AddHostedService<KnowledgeSyncWorker>();

        return services;
    }
}
