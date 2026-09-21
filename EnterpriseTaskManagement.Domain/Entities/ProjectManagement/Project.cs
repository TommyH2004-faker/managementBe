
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

        IsActive = true;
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

    public IReadOnlyCollection<ProjectMember> Members
        => _members.AsReadOnly();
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
    /// Có đang hoạt động hay không.
    /// </summary>
    public bool IsActive { get; private set; }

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
    public Result AddMember(Guid employeeId)
    {
        if (employeeId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        if (_members.Any(x =>
            x.EmployeeId == employeeId &&
            x.IsActive))
        {
            return Result.Failure(CommonErrors.Validation);
        }

        var memberResult = ProjectMember.Create(
            Id,
            employeeId);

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

    public Result Start()
    {
        if (Status != ProjectStatus.Planning)
            return Result.Failure(CommonErrors.Validation);

        Status = ProjectStatus.Active;

        return Result.Success();
    }

    public Result Complete()
    {
        if (Status == ProjectStatus.Completed)
            return Result.Success();

        Status = ProjectStatus.Completed;

        IsActive = false;

        return Result.Success();
    }

    public Result Cancel()
    {
        Status = ProjectStatus.Cancelled;

        IsActive = false;

        return Result.Success();
    }

    public Result PutOnHold()
    {
        Status = ProjectStatus.OnHold;

        return Result.Success();
    }

    public Result Resume()
    {
        Status = ProjectStatus.Active;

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