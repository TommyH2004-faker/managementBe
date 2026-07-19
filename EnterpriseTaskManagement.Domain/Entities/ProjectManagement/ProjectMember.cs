using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement.Enums;

namespace EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

/// <summary>
/// Thành viên tham gia dự án.
/// </summary>
public sealed class ProjectMember : BaseEntity
{
    private ProjectMember()
    {
    }

    private ProjectMember(
        Guid projectId,
        Guid employeeId,
        ProjectMemberRole role,
        DateTime joinedDate)
    {
        ProjectId = projectId;
        EmployeeId = employeeId;
        Role = role;
        JoinedDate = joinedDate;

        IsActive = true;
    }

    /// <summary>
    /// Dự án.
    /// </summary>
    public Guid ProjectId { get; private set; }

    /// <summary>
    /// Nhân viên.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Vai trò trong dự án.
    /// </summary>
    public ProjectMemberRole Role { get; private set; }

    /// <summary>
    /// Ngày tham gia.
    /// </summary>
    public DateTime JoinedDate { get; private set; }

    /// <summary>
    /// Ngày rời dự án.
    /// </summary>
    public DateTime? LeftDate { get; private set; }

    /// <summary>
    /// Có còn tham gia dự án hay không.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<ProjectMember> Create(
        Guid projectId,
        Guid employeeId,
        ProjectMemberRole role)
    {
        if (projectId == Guid.Empty)
            return Result.Failure<ProjectMember>(CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<ProjectMember>(CommonErrors.Validation);

        return Result.Success(
            new ProjectMember(
                projectId,
                employeeId,
                role,
                DateTime.UtcNow));
    }

    public Result ChangeRole(ProjectMemberRole role)
    {
        Role = role;

        return Result.Success();
    }

    public Result Remove()
    {
        LeftDate = DateTime.UtcNow;
        IsActive = false;

        return Result.Success();
    }

    public Result Restore()
    {
        LeftDate = null;
        IsActive = true;

        return Result.Success();
    }
}