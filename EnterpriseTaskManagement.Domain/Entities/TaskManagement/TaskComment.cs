
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Bình luận của Task.
/// </summary>
public sealed class TaskComment : BaseEntity
{
    private TaskComment()
    {
    }

    private TaskComment(
        Guid taskId,
        Guid employeeId,
        string content,
        Guid? parentCommentId)
    {
        TaskId = taskId;

        EmployeeId = employeeId;

        Content = content.Trim();

        ParentCommentId = parentCommentId;

        CreatedAt = DateTime.UtcNow;

        IsEdited = false;

        IsDeleted = false;
    }

    public Guid TaskId { get; private set; }
    public Guid? ParentCommentId { get; private set; }

    public TaskComment? ParentComment { get; private set; }

    public ICollection<TaskComment> Replies { get; private set; } = new List<TaskComment>();
    public Guid EmployeeId { get; private set; }

    public string Content { get; private set; } = default!;

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public bool IsEdited { get; private set; }

    public bool IsDeleted { get; private set; }
    private readonly List<CommentMention> _mentions = new();

    public IReadOnlyCollection<CommentMention> Mentions
        => _mentions.AsReadOnly();
    public User User { get; private set; } = default!;
    public static Result<TaskComment> Create(
        Guid taskId,
        Guid employeeId,
        string content,
        Guid? parentCommentId = null)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<TaskComment>(CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<TaskComment>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure<TaskComment>(CommonErrors.Validation);

        if (parentCommentId == Guid.Empty)
            return Result.Failure<TaskComment>(CommonErrors.Validation);

        return Result.Success(
            new TaskComment(
                taskId,
                employeeId,
                content,
                parentCommentId));
    }

    public Result Update(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure(CommonErrors.Validation);

        Content = content.Trim();

        UpdatedAt = DateTime.UtcNow;

        IsEdited = true;

        return Result.Success();
    }

    public Result Delete()
    {
        IsDeleted = true;

        return Result.Success();
    }

    public Result Restore()
    {
        IsDeleted = false;

        return Result.Success();
    }

    public Result AddMention(Guid employeeId)
    {
        if (employeeId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        if (_mentions.Any(m => m.EmployeeId == employeeId))
            return Result.Success();

        var mentionResult = CommentMention.Create(Id, employeeId);
        if (mentionResult.IsFailure)
            return mentionResult;

        _mentions.Add(mentionResult.Value);
        return Result.Success();
    }
}