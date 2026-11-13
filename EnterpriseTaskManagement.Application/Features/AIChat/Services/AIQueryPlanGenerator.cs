
using System.Text.Json;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Services;

public sealed class AIQueryPlanGenerator : IAIQueryPlanGenerator
{
    private readonly IGeminiChatService _geminiChatService;
    private readonly IAISchemaProvider _schemaProvider;
    private readonly AIQueryPlanValidator _validator;
    private readonly ILogger<AIQueryPlanGenerator> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public AIQueryPlanGenerator(
        IGeminiChatService geminiChatService,
        IAISchemaProvider schemaProvider,
        AIQueryPlanValidator validator,
        ILogger<AIQueryPlanGenerator> logger)
    {
        _geminiChatService = geminiChatService;
        _schemaProvider = schemaProvider;
        _validator = validator;
        _logger = logger;
    }

    public async Task<AIQueryPlanGenerationResult> GenerateAsync(
        string userMessage,
        List<GeminiMessage> history,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
        {
            return InvalidPlan("Câu hỏi không được để trống.");
        }

        var schema = _schemaProvider.GetSchema();

        var schemaJson = JsonSerializer.Serialize(
            schema,
            JsonOptions);

        var plan = await _geminiChatService.GenerateQueryPlanAsync(
    userMessage,
    schemaJson,
    history,
    cancellationToken);

if (plan is null)
{
    _logger.LogError(
        "QUERY PLAN FAILED: Gemini returned NULL. UserMessage: {UserMessage}",
        userMessage);

    return InvalidPlan("Gemini không trả về Query Plan.");
}

var isPersonal = IsPersonalQuery(userMessage);
plan = plan with
{
    UserQuestion = userMessage,
    IsPersonal = isPersonal
};

_logger.LogInformation(
    "QUERY PLAN RESULT: Message={Message}, Route={Route}, Entity={Entity}, Limit={Limit}, IsPersonal={IsPersonal}",
    userMessage,
    plan.Route,
    plan.Entity,
    plan.Limit,
    plan.IsPersonal);

var validation = _validator.Validate(plan);

if (!validation.IsValid)
{
    _logger.LogError(
        "QUERY PLAN VALIDATION FAILED: Message={Message}, Errors={Errors}",
        userMessage,
        string.Join(" | ", validation.Errors));

    return new AIQueryPlanGenerationResult(
        new AIQueryPlan { Route = "clarify" },
        false,
        validation.Errors);
}

_logger.LogInformation(
    "QUERY PLAN VALIDATED SUCCESSFULLY. Route={Route}, Entity={Entity}",
    plan.Route,
    plan.Entity);

return new AIQueryPlanGenerationResult(
    plan,
    true,
    Array.Empty<string>());
    }

    private static AIQueryPlanGenerationResult InvalidPlan(string error)
    {
        return new AIQueryPlanGenerationResult(
            new AIQueryPlan
            {
                Route = "clarify"
            },
            false,
            new[] { error });
    }

    private static bool IsPersonalQuery(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return false;

        var lower = message.ToLowerInvariant();
        return lower.Contains("của tôi") ||
               lower.Contains("cho tôi") ||
               lower.Contains("tôi có") ||
               lower.Contains("tôi đang") ||
               lower.Contains("tôi cần") ||
               lower.Contains("tôi phải") ||
               lower.Contains("của mình") ||
               lower.Contains("cho mình") ||
               lower.Contains("mình có") ||
               lower.Contains("mình đang") ||
               lower.Contains("giao cho tôi") ||
               lower.Contains("giao cho mình") ||
               lower.Contains("được giao") ||
               lower.Contains("my task") ||
               lower.Contains("my tasks") ||
               lower.Contains("assigned to me");
    }
}
