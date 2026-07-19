using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Người được nhắc trong bình luận.
/// </summary>
public sealed class CommentMention : BaseEntity
{
    private CommentMention()
    {
    }

    private CommentMention(
        Guid commentId,
        Guid employeeId)
    {
        CommentId = commentId;

        EmployeeId = employeeId;

        MentionedAt = DateTime.UtcNow;

        IsRead = false;
    }

    /// <summary>
    /// Bình luận.
    /// </summary>
    public Guid CommentId { get; private set; }

    /// <summary>
    /// Nhân viên được mention.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Thời điểm mention.
    /// </summary>
    public DateTime MentionedAt { get; private set; }

    /// <summary>
    /// Đã đọc chưa.
    /// </summary>
    public bool IsRead { get; private set; }

    public DateTime? ReadAt { get; private set; }

    public static Result<CommentMention> Create(
        Guid commentId,
        Guid employeeId)
    {
        if (commentId == Guid.Empty)
            return Result.Failure<CommentMention>(CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<CommentMention>(CommonErrors.Validation);

        return Result.Success(
            new CommentMention(
                commentId,
                employeeId));
    }

    public Result MarkAsRead()
    {
        IsRead = true;

        ReadAt = DateTime.UtcNow;

        return Result.Success();
    }
}