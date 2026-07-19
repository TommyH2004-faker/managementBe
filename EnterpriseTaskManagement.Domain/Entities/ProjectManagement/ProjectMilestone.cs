using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement.Enums;

namespace EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

/// <summary>
/// Mốc quan trọng của dự án.
/// </summary>
public sealed class ProjectMilestone : BaseEntity
{
    private ProjectMilestone()
    {
    }

    private ProjectMilestone(
        Guid projectId,
        string title,
        string description,
        DateTime startDate,
        DateTime dueDate)
    {
        ProjectId = projectId;

        Title = title.Trim();

        Description = description?.Trim() ?? string.Empty;

        StartDate = startDate;

        DueDate = dueDate;

        Status = MilestoneStatus.Pending;

        Progress = 0;

        IsActive = true;
    }

    /// <summary>
    /// Dự án.
    /// </summary>
    public Guid ProjectId { get; private set; }

    /// <summary>
    /// Tên milestone.
    /// </summary>
    public string Title { get; private set; } = default!;

    /// <summary>
    /// Mô tả.
    /// </summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    /// Ngày bắt đầu.
    /// </summary>
    public DateTime StartDate { get; private set; }

    /// <summary>
    /// Hạn hoàn thành.
    /// </summary>
    public DateTime DueDate { get; private set; }

    /// <summary>
    /// Ngày hoàn thành.
    /// </summary>
    public DateTime? CompletedDate { get; private set; }

    /// <summary>
    /// Tiến độ (%).
    /// </summary>
    public int Progress { get; private set; }

    /// <summary>
    /// Trạng thái.
    /// </summary>
    public MilestoneStatus Status { get; private set; }

    /// <summary>
    /// Có hoạt động hay không.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<ProjectMilestone> Create(
        Guid projectId,
        string title,
        string description,
        DateTime startDate,
        DateTime dueDate)
    {
        if (projectId == Guid.Empty)
            return Result.Failure<ProjectMilestone>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure<ProjectMilestone>(CommonErrors.Validation);

        if (dueDate < startDate)
            return Result.Failure<ProjectMilestone>(CommonErrors.Validation);

        return Result.Success(
            new ProjectMilestone(
                projectId,
                title,
                description,
                startDate,
                dueDate));
    }

    public Result Update(
        string title,
        string description,
        DateTime startDate,
        DateTime dueDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure(CommonErrors.Validation);

        if (dueDate < startDate)
            return Result.Failure(CommonErrors.Validation);

        Title = title.Trim();

        Description = description?.Trim() ?? string.Empty;

        StartDate = startDate;

        DueDate = dueDate;

        return Result.Success();
    }

    public Result Start()
    {
        if (Status == MilestoneStatus.Completed)
            return Result.Failure(CommonErrors.Validation);

        Status = MilestoneStatus.InProgress;

        return Result.Success();
    }

    public Result UpdateProgress(int progress)
    {
        if (progress < 0 || progress > 100)
            return Result.Failure(CommonErrors.Validation);

        Progress = progress;

        if (Progress == 100)
        {
            Status = MilestoneStatus.Completed;
            CompletedDate = DateTime.UtcNow;
        }

        return Result.Success();
    }

    public Result Complete()
    {
        Progress = 100;

        Status = MilestoneStatus.Completed;

        CompletedDate = DateTime.UtcNow;

        return Result.Success();
    }

    public Result Cancel()
    {
        Status = MilestoneStatus.Cancelled;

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