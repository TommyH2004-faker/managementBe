
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;


namespace EnterpriseTaskManagement.Domain.Entities.Kanban;

/// <summary>
/// Bảng Kanban của dự án.
/// </summary>
public sealed class KanbanBoard : AggregateRoot
{
    private KanbanBoard()
    {
    }

    private KanbanBoard(
        Guid projectId,
        string name,
        string description,
        BoardType boardType)
    {
        ProjectId = projectId;

        Name = name.Trim();

        Description = description?.Trim() ?? string.Empty;

        BoardType = boardType;

        IsDefault = false;

        IsActive = true;
    }

    /// <summary>
    /// Dự án sở hữu Board.
    /// </summary>
    public Guid ProjectId { get; private set; }

    /// <summary>
    /// Dự án.
    /// </summary>
    public Project Project { get; private set; } = default!;
    /// <summary>
    /// Các cột trong Board.
    /// </summary>
    private readonly List<KanbanColumn> _columns = new();

    public IReadOnlyCollection<KanbanColumn> Columns
        => _columns.AsReadOnly();
    
    /// <summary>
    /// Tên Board.
    /// </summary>
    public string Name { get; private set; } = default!;

    /// <summary>
    /// Mô tả.
    /// </summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    /// Loại Board.
    /// </summary>
    public BoardType BoardType { get; private set; }

    /// <summary>
    /// Có phải Board mặc định.
    /// </summary>
    public bool IsDefault { get; private set; }

    /// <summary>
    /// Hoạt động.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<KanbanBoard> Create(
        Guid projectId,
        string name,
        string description,
        BoardType boardType)
    {
        if (projectId == Guid.Empty)
            return Result.Failure<KanbanBoard>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<KanbanBoard>(
                CommonErrors.Validation);

        return Result.Success(
            new KanbanBoard(
                projectId,
                name,
                description,
                boardType));
    }

    public Result Update(
        string name,
        string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(CommonErrors.Validation);

        Name = name.Trim();

        Description = description?.Trim() ?? string.Empty;

        return Result.Success();
    }

    public Result SetDefault()
    {
        IsDefault = true;

        return Result.Success();
    }

    public Result RemoveDefault()
    {
        IsDefault = false;

        return Result.Success();
    }

    public Result Activate()
    {
        IsActive = true;

        return Result.Success();
    }

    public Result Deactivate()
    {
        IsActive = false;

        return Result.Success();
    }
}