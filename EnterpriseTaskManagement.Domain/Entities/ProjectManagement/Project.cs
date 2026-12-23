
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;


namespace EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

/// <summary>
/// Đại diện cho một dự án trong hệ thống.
/// </summary>
public sealed class Project : AggregateRoot
{
    private Project()
    {
    }

    private Project(
        string code,
        string name,
        string description,
        Guid departmentId,
        Guid managerId,
        DateTime startDate,
        DateTime? endDate,
        ProjectPriority priority)
    {
        Code = code.Trim();
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;

        DepartmentId = departmentId;
        ManagerId = managerId;

        StartDate = startDate;
        EndDate = endDate;

        Priority = priority;
        Status = ProjectStatus.Planning;
    }

    /// <summary>
    /// Mã dự án.
    /// </summary>
    public string Code { get; private set; } = default!;

    /// <summary>
    /// Tên dự án.
    /// </summary>
    public string Name { get; private set; } = default!;
    private readonly List<KanbanBoard> _kanbanBoards = new();

    public IReadOnlyCollection<KanbanBoard> KanbanBoards
        => _kanbanBoards.AsReadOnly();
    public ICollection<ProjectInvitation> ProjectInvitations
    {
        get;
        private set;
    } = new List<ProjectInvitation>();
    private readonly List<ProjectMember> _members = new();
    private readonly List<ProjectStatusHistory> _statusHistory = new();

    public IReadOnlyCollection<ProjectMember> Members
        => _members.AsReadOnly();
    public IReadOnlyCollection<ProjectStatusHistory> StatusHistory
        => _statusHistory.AsReadOnly();
    /// <summary>
    /// Mô tả dự án.
    /// </summary>
    public string Description { get; private set; } = string.Empty;
 

    /// <summary>
    /// Phòng ban quản lý dự án.
    /// </summary>
    public Guid DepartmentId { get; private set; }

    /// <summary>
    /// Trưởng dự án (EmployeeProfileId).
    /// </summary>
    public Guid ManagerId { get; private set; }

    /// <summary>
    /// Ngày bắt đầu.
    /// </summary>
    public DateTime StartDate { get; private set; }

    /// <summary>
    /// Ngày kết thúc dự kiến.
    /// </summary>
    public DateTime? EndDate { get; private set; }

    /// <summary>
    /// Mức độ ưu tiên.
    /// </summary>
    public ProjectPriority Priority { get; private set; }

    /// <summary>
    /// Trạng thái dự án.
    /// </summary>
    public ProjectStatus Status { get; private set; }

    /// <summary>
    /// Dự án có đang bị quá hạn kết thúc hay không (chưa hoàn thành/hủy và đã qua hết ngày EndDate theo giờ Việt Nam UTC+7).
    /// </summary>
    public bool IsOverdue => VietnamTime.IsDateOverdue(EndDate) && Status != ProjectStatus.Completed && Status != ProjectStatus.Cancelled;

    public string? StatusReason { get; private set; }
    public Guid? StatusChangedBy { get; private set; }
    public DateTime? StatusChangedAt { get; private set; }

    public static Result<Project> Create(
        string code,
        string name,
        string description,
        Guid departmentId,
        Guid managerId,
        DateTime startDate,
        DateTime? endDate,
        ProjectPriority priority)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure<Project>(CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<Project>(CommonErrors.Validation);

        if (departmentId == Guid.Empty)
            return Result.Failure<Project>(CommonErrors.Validation);

        if (managerId == Guid.Empty)
            return Result.Failure<Project>(CommonErrors.Validation);

        if (endDate.HasValue && endDate < startDate)
            return Result.Failure<Project>(CommonErrors.Validation);

        return Result.Success(
            new Project(
                code,
                name,
                description,
                departmentId,
                managerId,
                startDate,
                endDate,
                priority));
    }
    public Result AddMember(Guid employeeId, ProjectMemberRole role = ProjectMemberRole.Developer)
    {
        if (employeeId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        var existing = _members.FirstOrDefault(x => x.EmployeeId == employeeId);
        if (existing is not null)
        {
            if (existing.IsActive)
                return Result.Failure(CommonErrors.Validation);

            existing.Restore();
            existing.ChangeRole(role);
            return Result.Success();
        }

        var memberResult = ProjectMember.Create(
            Id,
            employeeId,
            role);

        if (memberResult.IsFailure)
            return Result.Failure(memberResult.Error);

        _members.Add(memberResult.Value!);

        return Result.Success();
    }

    /// <summary>
    /// Đảm bảo Quản lý dự án luôn tồn tại trong ProjectMembers với vai trò ProjectManager (idempotent).
    /// </summary>
    public Result EnsureManagerMember(Guid managerId)
    {
        if (managerId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        var existing = _members.FirstOrDefault(x => x.EmployeeId == managerId);
        if (existing is not null)
        {
            if (!existing.IsActive)
                existing.Restore();

            existing.ChangeRole(ProjectMemberRole.ProjectManager);
            return Result.Success();
        }

        var memberResult = ProjectMember.Create(
            Id,
            managerId,
            ProjectMemberRole.ProjectManager);

        if (memberResult.IsFailure)
            return Result.Failure(memberResult.Error);

        _members.Add(memberResult.Value!);
        return Result.Success();
    }
    public Result UpdateInformation(
        string name,
        string description,
        DateTime startDate,
        DateTime? endDate,
        ProjectPriority priority)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(CommonErrors.Validation);

        if (endDate.HasValue && endDate < startDate)
            return Result.Failure(CommonErrors.Validation);

        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;

        StartDate = startDate;
        EndDate = endDate;

        Priority = priority;

        return Result.Success();
    }

    public Result ChangeDepartment(Guid departmentId)
    {
        if (departmentId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        DepartmentId = departmentId;

        return Result.Success();
    }

    public Result ChangeManager(Guid managerId)
    {
        if (managerId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        ManagerId = managerId;

        return Result.Success();
    }

    public Result Start(Guid? changedBy = null, DateTime? changedAt = null)
    {
        if (Status != ProjectStatus.Planning)
            return Result.Failure(ProjectErrors.InvalidProjectStatus);

        ChangeStatus(ProjectStatus.Active, null, changedBy, changedAt);

        return Result.Success();
    }

    public Result Complete(Guid? changedBy = null, DateTime? changedAt = null, string? reason = null)
    {
        if (Status != ProjectStatus.Active)
            return Result.Failure(ProjectErrors.InvalidProjectStatus);

        ChangeStatus(ProjectStatus.Completed, reason, changedBy, changedAt);

        return Result.Success();
    }

    public Result Cancel(string? reason, Guid? changedBy = null, DateTime? changedAt = null)
    {
        if (Status is not (ProjectStatus.Planning or ProjectStatus.Active or ProjectStatus.OnHold))
            return Result.Failure(ProjectErrors.InvalidProjectStatus);

        ChangeStatus(ProjectStatus.Cancelled, reason, changedBy, changedAt);

        return Result.Success();
    }

    public Result PutOnHold(string? reason, Guid? changedBy = null, DateTime? changedAt = null)
    {
        if (Status != ProjectStatus.Active)
            return Result.Failure(ProjectErrors.InvalidProjectStatus);

        ChangeStatus(ProjectStatus.OnHold, reason, changedBy, changedAt);

        return Result.Success();
    }

    public Result Resume(Guid? changedBy = null, DateTime? changedAt = null)
    {
        if (Status != ProjectStatus.OnHold)
            return Result.Failure(ProjectErrors.InvalidProjectStatus);

        ChangeStatus(ProjectStatus.Active, null, changedBy, changedAt);

        return Result.Success();
    }

    public Result Reopen(Guid? changedBy = null, DateTime? changedAt = null)
    {
        if (Status is not (ProjectStatus.Completed or ProjectStatus.Cancelled))
            return Result.Failure(ProjectErrors.InvalidProjectStatus);

        ChangeStatus(ProjectStatus.Active, null, changedBy, changedAt);

        return Result.Success();
    }

    public Result ReturnToPlanning(string? reason = null, Guid? changedBy = null, DateTime? changedAt = null)
    {
        if (Status is not (ProjectStatus.Active or ProjectStatus.OnHold))
            return Result.Failure(ProjectErrors.InvalidProjectStatus);

        ChangeStatus(ProjectStatus.Planning, reason, changedBy, changedAt);

        return Result.Success();
    }

    private void ChangeStatus(
        ProjectStatus status,
        string? reason,
        Guid? changedBy,
        DateTime? changedAt)
    {
        var timestamp = changedAt ?? DateTime.UtcNow;
        var previousStatus = Status;
        Status = status;
        StatusReason = reason;
        StatusChangedBy = changedBy;
        StatusChangedAt = timestamp;
        _statusHistory.Add(ProjectStatusHistory.Create(
            Id, previousStatus, status, reason, changedBy, timestamp));
    }
}