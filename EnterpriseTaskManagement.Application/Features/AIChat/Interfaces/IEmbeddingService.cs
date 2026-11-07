namespace EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

/// <summary>
/// Giao tiếp với model embedding (Gemini Text Embedding).
/// </summary>
public interface IEmbeddingService
{
    /// <summary>Tạo vector embedding cho câu hỏi truy vấn (RETRIEVAL_QUERY).</summary>
    Task<float[]> EmbedQueryAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>Tạo vector embedding cho văn bản tài liệu cần lập chỉ mục (RETRIEVAL_DOCUMENT).</summary>
    Task<float[]> EmbedDocumentAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>Số chiều vector cấu hình (mặc định 768).</summary>
    int Dimensions { get; }

    /// <summary>Tên model đang dùng (ví dụ: text-embedding-004).</summary>
    string ModelName { get; }
}

