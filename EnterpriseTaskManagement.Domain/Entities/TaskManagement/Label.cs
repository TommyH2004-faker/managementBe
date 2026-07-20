
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Nhãn của Project dùng để phân loại Task.
/// </summary>
public sealed class Label : AggregateRoot
{
    private Label()
    {
    }

    private Label(
        Guid projectId,
        string name,
        string color,
        string? description)
    {
        ProjectId = projectId;

        Name = name.Trim();

        Color = color.Trim();

        Description = description?.Trim() ?? string.Empty;

        IsActive = true;
    }

    /// <summary>
    /// Project sở hữu Label.
    /// </summary>
    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = default!;
    /// <summary>
    /// Tên Label.
    /// </summary>
    public string Name { get; private set; } = default!;

    /// <summary>
    /// Màu hiển thị.
    /// Ví dụ: #FF0000
    /// </summary>
    public string Color { get; private set; } = "#808080";

    /// <summary>
    /// Mô tả.
    /// </summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    /// Đang sử dụng.
    /// </summary>
    public bool IsActive { get; private set; }
    private readonly List<Label> _labels = new();

    public IReadOnlyCollection<Label> Labels
        => _labels.AsReadOnly();
    public static Result<Label> Create(
        Guid projectId,
        string name,
        string color,
        string? description)
    {
        if (projectId == Guid.Empty)
            return Result.Failure<Label>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<Label>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(color))
            return Result.Failure<Label>(
                CommonErrors.Validation);

        return Result.Success(
            new Label(
                projectId,
                name,
                color,
                description));
    }

    /// <summary>
    /// Đổi tên Label.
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
    /// Đổi màu Label.
    /// </summary>
    public Result ChangeColor(string color)
    {
        if (string.IsNullOrWhiteSpace(color))
            return Result.Failure(
                CommonErrors.Validation);

        Color = color.Trim();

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
    /// Vô hiệu hóa Label.
    /// </summary>
    public Result Deactivate()
    {
        IsActive = false;

        return Result.Success();
    }

    /// <summary>
    /// Kích hoạt lại Label.
    /// </summary>
    public Result Activate()
    {
        IsActive = true;

        return Result.Success();
    }
}