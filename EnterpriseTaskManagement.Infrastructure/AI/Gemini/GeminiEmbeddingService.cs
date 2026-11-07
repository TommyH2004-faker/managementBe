using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.Infrastructure.AI.Gemini;

public sealed class GeminiEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiSettings _settings;
    private readonly ILogger<GeminiEmbeddingService> _logger;

    public int Dimensions => _settings.EmbeddingDimensions;
    public string ModelName => _settings.EmbeddingModel;

    public GeminiEmbeddingService(
        HttpClient httpClient,
        IOptions<GeminiSettings> options,
        ILogger<GeminiEmbeddingService> logger)
    {
        _httpClient = httpClient;
        _settings = options.Value;
        _logger = logger;
    }

    public Task<float[]> EmbedQueryAsync(string text, CancellationToken cancellationToken = default)
    {
        return GenerateEmbeddingAsync(text, "RETRIEVAL_QUERY", cancellationToken);
    }

    public Task<float[]> EmbedDocumentAsync(string text, CancellationToken cancellationToken = default)
    {
        return GenerateEmbeddingAsync(text, "RETRIEVAL_DOCUMENT", cancellationToken);
    }

    private async Task<float[]> GenerateEmbeddingAsync(
        string text,
        string taskType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey) || _settings.ApiKey.StartsWith("YOUR_"))
        {
            _logger.LogWarning("Gemini API Key not set. Returning deterministic hash-based mock embedding for development.");
            return GenerateDeterministicMockEmbedding(text, Dimensions);
        }

        try
        {
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_settings.EmbeddingModel}:embedContent?key={_settings.ApiKey}";

            var payload = new
            {
                model = $"models/{_settings.EmbeddingModel}",
                content = new
                {
                    parts = new[] { new { text } }
                },
                taskType
            };

            using var response = await _httpClient.PostAsJsonAsync(url, payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Gemini Embedding API failed: {StatusCode} - {Error}", response.StatusCode, err);
                return GenerateDeterministicMockEmbedding(text, Dimensions);
            }

            var resJson = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(cancellationToken);
            if (resJson?.Embedding?.Values != null && resJson.Embedding.Values.Count > 0)
            {
                return resJson.Embedding.Values.ToArray();
            }

            _logger.LogWarning("Empty embedding values returned from Gemini API.");
            return GenerateDeterministicMockEmbedding(text, Dimensions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception calling Gemini Embedding API.");
            return GenerateDeterministicMockEmbedding(text, Dimensions);
        }
    }

    /// <summary>
    /// Sinh embedding giả lập tất định khi chưa có API key để hệ thống không crash khi dev/test.
    /// </summary>
    private static float[] GenerateDeterministicMockEmbedding(string text, int dimensions)
    {
        var vector = new float[dimensions];
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        for (int i = 0; i < dimensions; i++)
        {
            var b = hash[i % hash.Length];
            vector[i] = (float)Math.Sin(b + i);
        }
        return vector;
    }

    private sealed class EmbeddingResponse
    {
        public EmbeddingData? Embedding { get; set; }
    }

    private sealed class EmbeddingData
    {
        public List<float>? Values { get; set; }
    }
}

