using System.Text;
using System.Text.Json;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Services;

/// <summary>
/// Tổng hợp kết quả từ SQL Tools và Vector Search thành khối Context cho LLM, kèm danh sách nguồn trích dẫn.
/// </summary>
public sealed class AIContextBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public (string ContextText, List<ChatSourceDto> Sources) Build(
        List<AIToolResult> toolResults,
        List<VectorSearchResult> vectorResults,
        int maxChars = 4000)
    {
        var sb = new StringBuilder();
        var sources = new List<ChatSourceDto>();
        var seenSourceIds = new HashSet<Guid>();

        // 1. Tổng hợp dữ liệu SQL
        if (toolResults.Count > 0)
        {
            sb.AppendLine("=== DỮ LIỆU CÓ CẤU TRÚC (SQL) ===");
            foreach (var tool in toolResults)
            {
                if (!tool.Success || tool.Data == null)
                    continue;

                sb.AppendLine($"[Kết quả từ công cụ: {tool.ToolName}]");
                var json = JsonSerializer.Serialize(tool.Data, JsonOptions);
                sb.AppendLine(json);
                sb.AppendLine();
            }
        }

        // 2. Tổng hợp dữ liệu Vector Chunks
        if (vectorResults.Count > 0)
        {
            sb.AppendLine("=== NỘI DUNG TƯƠNG ĐỒNG (VECTOR SEARCH) ===");
            foreach (var vec in vectorResults)
            {
                sb.AppendLine($"[Nguồn: {vec.SourceType} | ID: {vec.SourceId}]");
                sb.AppendLine(vec.Content);
                sb.AppendLine();

                if (seenSourceIds.Add(vec.SourceId))
                {
                    sources.Add(new ChatSourceDto(
                        SourceType: vec.SourceType,
                        SourceId: vec.SourceId,
                        Title: $"Nội dung {vec.SourceType}",
                        Description: vec.Content.Length > 150 ? vec.Content[..150] + "..." : vec.Content));
                }
            }
        }

        var fullText = sb.ToString();
        if (fullText.Length > maxChars)
        {
            fullText = fullText[..maxChars] + "\n...(nội dung đã được cắt bớt để bảo đảm kích thước)...";
        }

        return (fullText, sources);
    }
}

