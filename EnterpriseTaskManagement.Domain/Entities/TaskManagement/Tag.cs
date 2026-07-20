
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Thẻ (Tag) dùng để gắn cho Task.
/// </summary>
public sealed class Tag : AggregateRoot
{
    private Tag()
    {
    }

    private Tag(
        Guid projectId,
        string name,
        string? description)
    {
        ProjectId = projectId;

        Name = name.Trim();

        Description = description?.Trim() ?? string.Empty;

        IsActive = true;
    }

    /// <summary>
    /// Dự án sở hữu Tag.
    /// </summary>
    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = default!;
    /// <summary>
    /// Tên Tag.
    /// </summary>
    public string Name { get; private set; } = default!;

    /// <summary>
    /// Mô tả.
    /// </summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    /// Đang sử dụng.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<Tag> Create(
        Guid projectId,
        string name,
        string? description)
    {
        if (projectId == Guid.Empty)
            return Result.Failure<Tag>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<Tag>(
                CommonErrors.Validation);

        return Result.Success(
            new Tag(
                projectId,
                name,
                description));
    }

    /// <summary>
    /// Đổi tên Tag.
    /// </summary>
    public Result Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(
                CommonErrors.Validation);

        Name = name.Trim();

        return Result.Success();
    }

    /// <summary>
    /// Cập nhật mô tả.
    /// </summary>
    public Result UpdateDescription(string? description)
    {
        Description = description?.Trim() ?? string.Empty;

        return Result.Success();
    }

    /// <summary>
    /// Vô hiệu hóa Tag.
    /// </summary>
    public Result Deactivate()
    {
        IsActive = false;

        return Result.Success();
    }

    /// <summary>
    /// Kích hoạt lại Tag.
    /// </summary>
    public Result Activate()
    {
        IsActive = true;

        return Result.Success();
    }
}