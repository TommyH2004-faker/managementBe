using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Services;

/// <summary>
/// Validate kết quả từ Router LLM, đảm bảo an toàn và fallback khi cần.
/// </summary>
public sealed class AIQueryRouter
{
    private readonly IAIDataQueryService _queryService;
    private readonly ILogger<AIQueryRouter> _logger;

    private static readonly HashSet<string> ValidRoutes = new(StringComparer.OrdinalIgnoreCase)
    {
        "sql", "vector", "hybrid", "clarify", "out_of_scope"
    };

    public AIQueryRouter(IAIDataQueryService queryService, ILogger<AIQueryRouter> logger)
    {
        _queryService = queryService;
        _logger = logger;
    }

    /// <summary>
    /// Kiểm tra và chuẩn hóa cấu trúc RouterResult trả về từ LLM.
    /// </summary>
    public RouterResult ValidateAndNormalize(RouterResult? raw)
    {
        if (raw == null || string.IsNullOrWhiteSpace(raw.Route))
        {
            _logger.LogWarning("Raw router result is null or empty. Fallback to clarify.");
            return new RouterResult("clarify", new List<ToolCall>());
        }

        var normalizedRoute = raw.Route.Trim().ToLowerInvariant();
        if (!ValidRoutes.Contains(normalizedRoute))
        {
            _logger.LogWarning("Unrecognized route '{Route}'. Fallback to clarify.", raw.Route);
            return new RouterResult("clarify", new List<ToolCall>());
        }

        if (normalizedRoute is "clarify" or "out_of_scope")
        {
            return new RouterResult(normalizedRoute, new List<ToolCall>());
        }

        var registered = new HashSet<string>(_queryService.RegisteredTools, StringComparer.OrdinalIgnoreCase);
        var validCalls = new List<ToolCall>();

        foreach (var call in raw.Calls ?? Enumerable.Empty<ToolCall>())
        {
            if (string.IsNullOrWhiteSpace(call.Tool))
                continue;

            if (registered.Contains(call.Tool.Trim()))
            {
                validCalls.Add(call with { Tool = call.Tool.Trim() });
            }
            else
            {
                _logger.LogWarning("Tool '{Tool}' is not registered in system. Filtered out.", call.Tool);
            }
        }

        // Nếu câu hỏi yêu cầu sql/hybrid mà không có tool hợp lệ nào
        if (validCalls.Count == 0 && normalizedRoute != "vector")
        {
            _logger.LogInformation("No valid tools found for route '{Route}'. Switching to vector or clarify.", normalizedRoute);
            return new RouterResult("vector", new List<ToolCall>());
        }

        return new RouterResult(normalizedRoute, validCalls);
    }
}

