using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

public sealed record GeminiMessage(string Role, string Content);

public sealed record ToolCall(string Tool, Dictionary<string, string> Parameters);

public sealed record RouterResult(string Route, List<ToolCall> Calls);

/// <summary>
/// Giao tiếp với Gemini LLM (Routing & Answer Generation).
/// </summary>
public interface IGeminiChatService
{
    /// <summary>
    /// Định tuyến câu hỏi người dùng bằng function calling / structured output.
    /// </summary>
    Task<RouterResult> RouteAsync(string userMessage, List<GeminiMessage> history, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sinh câu trả lời hoàn chỉnh dựa trên context và lịch sử hội thoại.
    /// </summary>
    Task<string> GenerateAnswerAsync(
        string systemPrompt,
        string contextBlock,
        List<GeminiMessage> history,
        string userMessage,
        CancellationToken cancellationToken = default);
        /// <summary>
    /// Sinh kế hoạch truy vấn AI dựa trên tin nhắn người dùng và schema.
    /// </summary>
    Task<AIQueryPlan?> GenerateQueryPlanAsync(
    string userMessage,
    string schemaJson,
    List<GeminiMessage> history,
    CancellationToken cancellationToken = default);
}

