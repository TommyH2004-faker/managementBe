namespace EnterpriseTaskManagement.Infrastructure.AI.Gemini;

public sealed class GeminiSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string ChatModel { get; set; } = "gemini-2.0-flash";
    public string RouterModel { get; set; } = "gemini-2.0-flash";
    public string EmbeddingModel { get; set; } = "text-embedding-004";
    public int EmbeddingDimensions { get; set; } = 768;
    public int MaxHistoryMessages { get; set; } = 10;
    public int MaxContextChars { get; set; } = 4000;
    public int TopK { get; set; } = 5;
    public int TimeoutSeconds { get; set; } = 30;
    public int MaxRetries { get; set; } = 3;
    public float Temperature { get; set; } = 0.1f;
    public bool EnableBackfillOnStartup { get; set; } = false;
}

