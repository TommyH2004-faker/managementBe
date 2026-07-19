using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Communication.Enums;

namespace EnterpriseTaskManagement.Domain.Entities.Communication;

/// <summary>
/// Cuộc hội thoại.
/// </summary>
public sealed class Conversation : AggregateRoot
{
    private readonly List<ConversationMember> _members = new();

    private readonly List<Message> _messages = new();

    private readonly List<MessageDraft> _drafts = new();

    private Conversation()
    {
    }

    private Conversation(
        string name,
        ConversationType conversationType,
        Guid createdBy)
    {
        Name = name.Trim();

        ConversationType = conversationType;

        CreatedBy = createdBy;

        CreatedAt = DateTime.UtcNow;

        IsArchived = false;
    }

    /// <summary>
    /// Tên cuộc hội thoại.
    /// </summary>
    public string Name { get; private set; } = default!;

    /// <summary>
    /// Loại cuộc hội thoại.
    /// </summary>
    public ConversationType ConversationType { get; private set; }

    /// <summary>
    /// Project nếu là Project Chat.
    /// </summary>
    public Guid? ProjectId { get; private set; }

    /// <summary>
    /// Department nếu là Department Chat.
    /// </summary>
    public Guid? DepartmentId { get; private set; }

    /// <summary>
    /// Người tạo.
    /// </summary>
    public Guid CreatedBy { get; private set; }

    /// <summary>
    /// Thời điểm tạo.
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Lưu trữ cuộc hội thoại.
    /// </summary>
    public bool IsArchived { get; private set; }

    public IReadOnlyCollection<ConversationMember> Members
        => _members.AsReadOnly();

    public IReadOnlyCollection<Message> Messages
        => _messages.AsReadOnly();

    public static Result<Conversation> Create(
        string name,
        ConversationType conversationType,
        Guid createdBy)
    {
        if (createdBy == Guid.Empty)
            return Result.Failure<Conversation>(
                CommonErrors.Validation);

        if (conversationType != ConversationType.Direct &&
            string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Conversation>(
                CommonErrors.Validation);
        }

        return Result.Success(
            new Conversation(
                name ?? string.Empty,
                conversationType,
                createdBy));
    }

    /// <summary>
    /// Đổi tên cuộc hội thoại.
    /// </summary>
    public Result Rename(string name)
    {
        if (ConversationType == ConversationType.Direct)
            return Result.Success();

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(
                CommonErrors.Validation);

        Name = name.Trim();

        return Result.Success();
    }

    /// <summary>
    /// Liên kết với Project.
    /// </summary>
    public Result AssignProject(Guid projectId)
    {
        if (projectId == Guid.Empty)
            return Result.Failure(
                CommonErrors.Validation);

        ProjectId = projectId;

        return Result.Success();
    }

    /// <summary>
    /// Liên kết với Department.
    /// </summary>
    public Result AssignDepartment(Guid departmentId)
    {
        if (departmentId == Guid.Empty)
            return Result.Failure(
                CommonErrors.Validation);

        DepartmentId = departmentId;

        return Result.Success();
    }

    /// <summary>
    /// Lưu trữ cuộc hội thoại.
    /// </summary>
    public Result Archive()
    {
        IsArchived = true;

        return Result.Success();
    }

    /// <summary>
    /// Khôi phục cuộc hội thoại.
    /// </summary>
    public Result Restore()
    {
        IsArchived = false;

        return Result.Success();
    }
}