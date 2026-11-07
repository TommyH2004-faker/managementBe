using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery;

public sealed class AIDataQueryService : IAIDataQueryService
{
    private readonly Dictionary<string, ITool> _tools;
    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<AIDataQueryService> _logger;

    public IReadOnlyList<string> RegisteredTools => _tools.Keys.ToList();

    public AIDataQueryService(
        IEnumerable<ITool> tools,
        ApplicationDbContext dbContext,
        ILogger<AIDataQueryService> logger)
    {
        _tools = tools.ToDictionary(t => t.Name, t => t, StringComparer.OrdinalIgnoreCase);
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<AIToolResult> ExecuteToolAsync(
        string toolName,
        Dictionary<string, string> parameters,
        AIQueryContext context,
        CancellationToken cancellationToken = default)
    {
        if (!_tools.TryGetValue(toolName, out var tool))
        {
            _logger.LogWarning("Attempted to execute unregistered tool: {ToolName}", toolName);
            return new AIToolResult(toolName, Success: false, Data: null, Error: $"Công cụ '{toolName}' không tồn tại trong hệ thống.");
        }

        try
        {
            _logger.LogInformation("Executing AI tool {ToolName} with {ParamCount} parameters for user {UserId}",
                toolName, parameters.Count, context.UserId);

            var data = await tool.ExecuteAsync(parameters, context, _dbContext, cancellationToken);
            return new AIToolResult(toolName, Success: true, Data: data, Error: null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while executing AI tool {ToolName}", toolName);
            return new AIToolResult(toolName, Success: false, Data: null, Error: ex.Message);
        }
    }
}

