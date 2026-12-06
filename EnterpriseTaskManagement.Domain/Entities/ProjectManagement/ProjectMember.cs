using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Interfaces;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;

namespace EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

public sealed class ProjectMember : BaseEntity 
{
    private ProjectMember()
    {
    }

    private ProjectMember(
        Guid projectId,
        Guid employeeId,
        DateTime joinedDate)
    {
        ProjectId = projectId;
        EmployeeId = employeeId;
        JoinedDate = joinedDate;
        IsActive = true;
    }

    public Guid ProjectId { get; private set; }

    /// <summary>
    /// User.Id của nhân viên.
    /// Tên EmployeeId được giữ lại để tránh thay đổi contract/database hiện tại.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    public ProjectMemberRole Role { get; private set; }

    /// <summary>
    /// EmployeeId thực tế tham chiếu đến User.Id.
    /// Thông tin EmployeeProfile được truy cập qua User.EmployeeProfile.
    /// </summary>
    public User User { get; private set; } = default!;

    public DateTime JoinedDate { get; private set; }

    public DateTime? LeftDate { get; private set; }

    public DateTime? RemovedAt { get; private set; }

    public Guid? RemovedByUserId { get; private set; }

    public bool IsActive { get; private set; }

    public static Result<ProjectMember> Create(
        Guid projectId,
        Guid userId,
        ProjectMemberRole role = ProjectMemberRole.Developer)
    {
        if (projectId == Guid.Empty)
            return Result.Failure<ProjectMember>(
                ProjectMemberErrors.InvalidProjectId);

        if (userId == Guid.Empty)
            return Result.Failure<ProjectMember>(
                ProjectMemberErrors.InvalidUserId);

        var member = new ProjectMember
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            EmployeeId = userId,
            Role = role,
            JoinedDate = DateTime.UtcNow,
            IsActive = true,
        };

        return Result.Success(member);
    }

    public Result ChangeRole(ProjectMemberRole role)
    {
        Role = role;
        return Result.Success();
    }

    public Result Remove(Guid? removedByUserId = null, DateTime? removedAtUtc = null)
    {
        var now = removedAtUtc ?? DateTime.UtcNow;
        LeftDate = now;
        RemovedAt = now;
        RemovedByUserId = removedByUserId is { } uid && uid != Guid.Empty ? uid : null;
        IsActive = false;

        return Result.Success();
    }

    public Result Restore()
    {
        LeftDate = null;
        RemovedAt = null;
        RemovedByUserId = null;
        IsActive = true;

        return Result.Success();
    }
}