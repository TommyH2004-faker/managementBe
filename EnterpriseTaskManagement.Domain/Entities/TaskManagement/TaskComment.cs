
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
        string content)
    {
        TaskId = taskId;

        EmployeeId = employeeId;

        Content = content.Trim();

        CreatedAt = DateTime.UtcNow;

        IsEdited = false;

        IsDeleted = false;
    }

    public Guid TaskId { get; private set; }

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
        string content)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<TaskComment>(CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<TaskComment>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure<TaskComment>(CommonErrors.Validation);

        return Result.Success(
            new TaskComment(
                taskId,
                employeeId,
                content));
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
}