
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Công việc trong dự án.
/// </summary>
public sealed class TaskItem : AggregateRoot
{
    private TaskItem()
    {

    }

    private TaskItem(
        Guid projectId,
        Guid boardId,
        Guid columnId,
        string title,
        string description,
        TaskType type,
        TaskPriority priority,
        Guid reporterId,
        DateTime? startDate,
        DateTime? dueDate)
    {
        ProjectId = projectId;

        BoardId = boardId;

        ColumnId = columnId;

        Title = title.Trim();

        Description = description?.Trim() ?? string.Empty;

        TaskType = type;

        Priority = priority;

        StartDate = startDate;

        DueDate = dueDate;

        Status = Enums.TaskManagementEnum.TaskStatus.Todo;

        ReporterId = reporterId;

        StoryPoint = 0;

        EstimateHour = 0;

        Progress = 0;

        Position = 0;

        IsArchived = false;
    }

    /// <summary>
    /// Dự án.
    /// </summary>
    public Guid ProjectId { get; private set; }

    /// <summary>
    /// Kanban Board.
    /// </summary>
    public Guid BoardId { get; private set; }

    /// <summary>
    /// Cột hiện tại.
    /// </summary>
    public Guid ColumnId { get; private set; }

    /// <summary>
    /// Task cha.
    /// </summary>
    public Guid? ParentTaskId { get; private set; }

    /// <summary>
    /// Tiêu đề.
    /// </summary>
    public string Title { get; private set; } = default!;

    /// <summary>
    /// Mô tả.
    /// </summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    /// Loại Task.
    /// </summary>
    public TaskType TaskType { get; private set; }

    /// <summary>
    /// Độ ưu tiên.
    /// </summary>
    public TaskPriority Priority { get; private set; }

    /// <summary>
    /// Trạng thái.
    /// </summary>
    public Enums.TaskManagementEnum.TaskStatus Status { get; private set; }

    /// <summary>
    /// Người tạo.
    /// </summary>
    public Guid ReporterId { get; private set; }

    /// <summary>
    /// Milestone.
    /// </summary>
    public Guid? MilestoneId { get; private set; }

    /// <summary>
    /// Story Point.
    /// </summary>
    public int StoryPoint { get; private set; }

    /// <summary>
    /// Giờ ước lượng.
    /// </summary>
    public decimal EstimateHour { get; private set; }

    /// <summary>
    /// Phần trăm hoàn thành.
    /// </summary>
    public int Progress { get; private set; }

    public int Position { get; private set; }

    public DateTime? StartDate { get; private set; }

    public DateTime? DueDate { get; private set; }

    public DateTime? CompletedDate { get; private set; }

    public bool IsArchived { get; private set; }
    private readonly List<Checklist> _checklists = new();

    public IReadOnlyCollection<Checklist> Checklists
        => _checklists.AsReadOnly();

        public static Result<TaskItem> Create(
        Guid projectId,
        Guid boardId,
        Guid columnId,
        string title,
        string description,
        TaskType type,
        TaskPriority priority,
        Guid reporterId,
        DateTime? startDate,
        DateTime? dueDate)
    {
        if (projectId == Guid.Empty)
            return Result.Failure<TaskItem>(
                CommonErrors.Validation);

        if (boardId == Guid.Empty)
            return Result.Failure<TaskItem>(
                CommonErrors.Validation);

        if (columnId == Guid.Empty)
            return Result.Failure<TaskItem>(
                CommonErrors.Validation);

        if (reporterId == Guid.Empty)
            return Result.Failure<TaskItem>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure<TaskItem>(
                CommonErrors.Validation);

        if (startDate.HasValue &&
            dueDate.HasValue &&
            dueDate.Value < startDate.Value)
        {
            return Result.Failure<TaskItem>(
                CommonErrors.Validation);
        }

        return Result.Success(
            new TaskItem(
                projectId,
                boardId,
                columnId,
                title,
                description,
                type,
                priority,
                reporterId,
                startDate,
                dueDate));
    }
        public Result Estimate(decimal hour)
    {
        if(hour < 0)
            return Result.Failure(CommonErrors.Validation);

        EstimateHour = hour;

        return Result.Success();
    }
    public Result Update(
        string title,
        string description)
    {
        if(string.IsNullOrWhiteSpace(title))
            return Result.Failure(CommonErrors.Validation);

        Title = title.Trim();

        Description = description?.Trim() ?? string.Empty;

        return Result.Success();
    }

    public Result ChangePriority(TaskPriority priority)
    {
        Priority = priority;

        return Result.Success();
    }

    public Result ChangeStatus(Enums.TaskManagementEnum.TaskStatus status)
    {
        Status = status;

        if(status == Enums.TaskManagementEnum.TaskStatus.Done)
        {
            Progress = 100;

            CompletedDate = DateTime.UtcNow;
        }

        return Result.Success();
    }

    public Result MoveToColumn(
        Guid columnId,
        int position,
        Enums.TaskManagementEnum.TaskStatus status)
    {
        if (columnId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        if (position < 0)
            return Result.Failure(CommonErrors.Validation);

        ColumnId = columnId;
        Position = position;
        Status = status;

        if (status == Enums.TaskManagementEnum.TaskStatus.Done)
        {
            Progress = 100;
            CompletedDate = DateTime.UtcNow;
        }
        else
        {
            CompletedDate = null;
        }

        return Result.Success();
    }

    public Result SetPosition(int position)
    {
        if (position < 0)
            return Result.Failure(CommonErrors.Validation);

        Position = position;
        return Result.Success();
    }

    public Result SetParent(Guid parentTaskId)
    {
        if(parentTaskId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        ParentTaskId = parentTaskId;

        return Result.Success();
    }

    public Result AssignMilestone(Guid milestoneId)
    {
        if(milestoneId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        MilestoneId = milestoneId;

        return Result.Success();
    }

  

    public Result SetStoryPoint(int point)
    {
        if(point < 0)
            return Result.Failure(CommonErrors.Validation);

        StoryPoint = point;

        return Result.Success();
    }

    public Result UpdateProgress(int progress)
    {
        if(progress <0 || progress>100)
            return Result.Failure(CommonErrors.Validation);

        Progress = progress;

        return Result.Success();
    }

    public Result SetSchedule(
        DateTime? start,
        DateTime? due)
    {
        if(start.HasValue &&
           due.HasValue &&
           due < start)
            return Result.Failure(CommonErrors.Validation);

        StartDate = start;

        DueDate = due;

        return Result.Success();
    }

    public Result Archive()
    {
        IsArchived = true;

        return Result.Success();
    }

    public Result Delete(Guid? userId)
    {
        SoftDelete(userId);

        return Result.Success();
    }
}