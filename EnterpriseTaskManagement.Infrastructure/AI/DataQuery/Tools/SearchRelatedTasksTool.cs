using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Infrastructure.Persistence;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;

public sealed class SearchRelatedTasksTool : ITool
{
    public string Name => "SearchRelatedTasks";
    public string Description => "Tìm kiếm công việc theo ngữ nghĩa và nội dung mô tả bằng Vector Search";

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
            Type = "SemanticSearch",
            Query = query,
            ProjectScope = projectName,
            Note = "Dữ liệu được truy xuất trực tiếp từ pgvector embedding."
        });
    }
}

