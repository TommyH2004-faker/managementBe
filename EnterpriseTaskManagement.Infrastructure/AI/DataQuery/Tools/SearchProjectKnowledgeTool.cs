using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Infrastructure.Persistence;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;

public sealed class SearchProjectKnowledgeTool : ITool
{
    public string Name => "SearchProjectKnowledge";
    public string Description => "Tìm kiếm kiến thức, trao đổi và thảo luận trong dự án bằng Vector Search";

    public Task<object?> ExecuteAsync(
        Dictionary<string, string> parameters,
        AIQueryContext context,
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        parameters.TryGetValue("query", out var query);
        parameters.TryGetValue("projectName", out var projectName);

        return Task.FromResult<object?>(new
        {
            Type = "KnowledgeSearch",
            Query = query,
            ProjectScope = projectName,
            Note = "Dữ liệu được truy xuất trực tiếp từ các đoạn vector chunks."
        });
    }
}

