using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.AI;

/// <summary>
/// Đại diện cho một tin nhắn (người dùng hoặc trợ lý AI) trong hội thoại.
/// </summary>
public sealed class AIChatMessage : BaseEntity
{
    private AIChatMessage()
    {
    }

    private AIChatMessage(
        Guid conversationId,
        string role,
        string content,
        string? toolUsed,
        string? sources)
    {
        Id = Guid.NewGuid();
        ConversationId = conversationId;
        Role = role.ToLowerInvariant();
        Content = content;
        ToolUsed = toolUsed;
        Sources = sources;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>Mã cuộc hội thoại.</summary>
    public Guid ConversationId { get; private set; }

    /// <summary>Vai trò: "user" hoặc "assistant" (hoặc "system").</summary>
    public string Role { get; private set; } = default!;

    /// <summary>Nội dung câu hỏi hoặc câu trả lời.</summary>
    public string Content { get; private set; } = default!;

    /// <summary>Thông tin công cụ đã được thực thi (JSON định dạng).</summary>
    public string? ToolUsed { get; private set; }

    /// <summary>Danh sách nguồn dữ liệu tham chiếu (JSON array của ChatSourceDto).</summary>
    public string? Sources { get; private set; }

    /// <summary>Thời điểm gửi tin nhắn.</summary>
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public static Result<AIChatMessage> Create(
        Guid conversationId,
        string role,
        string content,
        string? toolUsed = null,
        string? sources = null)
    {
        if (conversationId == Guid.Empty)
            return Result.Failure<AIChatMessage>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(role))
            return Result.Failure<AIChatMessage>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure<AIChatMessage>(CommonErrors.Validation);

        return Result.Success(new AIChatMessage(conversationId, role, content, toolUsed, sources));
    }
}

