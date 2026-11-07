
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

public interface IAIQueryPlanGenerator
{
    Task<AIQueryPlanGenerationResult> GenerateAsync(
        string userMessage,
        List<GeminiMessage> history,
        CancellationToken cancellationToken = default);
}

public sealed record AIQueryPlanGenerationResult(
    AIQueryPlan Plan,
    bool IsValid,
    IReadOnlyList<string> Errors);
