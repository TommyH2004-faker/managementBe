using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.AI;

/// <summary>
/// Đại diện cho phiên hội thoại hỏi đáp AI của người dùng.
/// </summary>
public sealed class AIConversation : AggregateRoot
{
    private AIConversation()
    {
    }

    private AIConversation(Guid userId, string title)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Title = string.IsNullOrWhiteSpace(title) ? "Cuộc trò chuyện mới" : title.Trim();
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>ID người dùng sở hữu cuộc hội thoại.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Tiêu đề tóm tắt cuộc hội thoại.</summary>
    public string Title { get; private set; } = default!;

    /// <summary>Trạng thái kích hoạt (false nếu đã bị xóa/ẩn).</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Thời gian tin nhắn gần nhất.</summary>
    public DateTime? LastMessageAt { get; private set; }

    public static Result<AIConversation> Create(Guid userId, string? title = null)
    {
        if (userId == Guid.Empty)
            return Result.Failure<AIConversation>(CommonErrors.Validation);

        return Result.Success(new AIConversation(userId, title ?? "Cuộc trò chuyện mới"));
    }

    public Result UpdateTitle(string newTitle)
    {
        if (string.IsNullOrWhiteSpace(newTitle))
            return Result.Failure(CommonErrors.Validation);

        Title = newTitle.Trim();
        UpdatedAt = DateTime.UtcNow;
        return Result.Success();
    }

    public void UpdateLastMessage()
    {
        LastMessageAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }
}

