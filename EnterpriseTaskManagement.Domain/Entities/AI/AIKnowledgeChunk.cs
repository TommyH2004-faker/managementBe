using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.AI;

/// <summary>
/// Đoạn tri thức đã chia nhỏ (chunk) phục vụ vector search và RAG.
/// </summary>
public sealed class AIKnowledgeChunk : BaseEntity
{
    private AIKnowledgeChunk()
    {
    }

    private AIKnowledgeChunk(
        string sourceType,
        Guid sourceId,
        int chunkIndex,
        string content,
        string contentHash,
        string embeddingModel,
        Guid? projectId,
        Guid? departmentId,
        string? metadata,
        DateTime sourceUpdatedAt)
    {
        Id = Guid.NewGuid();
        SourceType = sourceType;
        SourceId = sourceId;
        ChunkIndex = chunkIndex;
        Content = content;
        ContentHash = contentHash;
        EmbeddingModel = embeddingModel;
        ProjectId = projectId;
        DepartmentId = departmentId;
        Metadata = metadata;
        SourceUpdatedAt = sourceUpdatedAt;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>Loại nguồn: Task, Project, Comment, Document.</summary>
    public string SourceType { get; private set; } = default!;

    /// <summary>ID bản ghi gốc trong hệ thống.</summary>
    public Guid SourceId { get; private set; }

    /// <summary>Thứ tự phân đoạn nếu nội dung dài.</summary>
    public int ChunkIndex { get; private set; }

    /// <summary>Nội dung văn bản được dùng để embedding.</summary>
    public string Content { get; private set; } = default!;

    /// <summary>Hash SHA256 của nội dung để kiểm tra trùng lặp.</summary>
    public string ContentHash { get; private set; } = default!;

    /// <summary>Tên model embedding (ví dụ: text-embedding-004).</summary>
    public string EmbeddingModel { get; private set; } = default!;

    /// <summary>Cột phân quyền: Thuộc dự án nào (nếu có).</summary>
    public Guid? ProjectId { get; private set; }

    /// <summary>Cột phân quyền: Thuộc phòng ban nào (nếu có).</summary>
    public Guid? DepartmentId { get; private set; }

    /// <summary>false nếu dữ liệu gốc bị xóa/ẩn/archive.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Metadata bổ sung (JSON).</summary>
    public string? Metadata { get; private set; }

    /// <summary>Thời điểm dữ liệu gốc cập nhật lần cuối.</summary>
    public DateTime SourceUpdatedAt { get; private set; }

    /// <summary>Thời điểm tạo chunk.</summary>
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    /// <summary>Thời điểm cập nhật chunk.</summary>
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public static Result<AIKnowledgeChunk> Create(
        string sourceType,
        Guid sourceId,
        int chunkIndex,
        string content,
        string contentHash,
        string embeddingModel,
        Guid? projectId = null,
        Guid? departmentId = null,
        string? metadata = null,
        DateTime? sourceUpdatedAt = null)
    {
        if (string.IsNullOrWhiteSpace(sourceType))
            return Result.Failure<AIKnowledgeChunk>(CommonErrors.Validation);

        if (sourceId == Guid.Empty)
            return Result.Failure<AIKnowledgeChunk>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure<AIKnowledgeChunk>(CommonErrors.Validation);

        return Result.Success(new AIKnowledgeChunk(
            sourceType,
            sourceId,
            chunkIndex,
            content,
            contentHash,
            embeddingModel,
            projectId,
            departmentId,
            metadata,
            sourceUpdatedAt ?? DateTime.UtcNow));
    }

    public void UpdateContent(string content, string contentHash, string embeddingModel, DateTime sourceUpdatedAt)
    {
        Content = content;
        ContentHash = contentHash;
        EmbeddingModel = embeddingModel;
        SourceUpdatedAt = sourceUpdatedAt;
        UpdatedAt = DateTime.UtcNow;
        IsActive = true;
    }

    public void UpdateScope(Guid? projectId, Guid? departmentId)
    {
        ProjectId = projectId;
        DepartmentId = departmentId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Reactivate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }
}

