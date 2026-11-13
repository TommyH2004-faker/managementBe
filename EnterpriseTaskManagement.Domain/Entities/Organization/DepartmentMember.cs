using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Organization;

public sealed class DepartmentMember : BaseEntity
{
    private DepartmentMember()
    {
    }

    private DepartmentMember(
        Guid departmentId,
        Guid userId,
        DepartmentMemberRole role,
        DateTime joinedDate)
    {
        Id = Guid.NewGuid();
        DepartmentId = departmentId;
        UserId = userId;
        Role = role;
        JoinedDate = joinedDate;
        IsActive = true;
    }

    public Guid DepartmentId { get; private set; }
    public Department Department { get; private set; } = default!;

    public Guid UserId { get; private set; }
    public User User { get; private set; } = default!;

    public DepartmentMemberRole Role { get; private set; }

    public DateTime JoinedDate { get; private set; }
    public DateTime? LeftDate { get; private set; }
    public bool IsActive { get; private set; }

    public static Result<DepartmentMember> Create(
        Guid departmentId,
        Guid userId,
        DepartmentMemberRole role = DepartmentMemberRole.Member,
        DateTime? joinedDate = null)
    {
        if (departmentId == Guid.Empty)
            return Result.Failure<DepartmentMember>(DepartmentMemberErrors.InvalidDepartmentId);

        if (userId == Guid.Empty)
            return Result.Failure<DepartmentMember>(DepartmentMemberErrors.InvalidUserId);

        var member = new DepartmentMember(
            departmentId,
            userId,
            role,
            joinedDate ?? DateTime.UtcNow);

        return Result.Success(member);
    }

    public Result ChangeRole(DepartmentMemberRole newRole)
    {
        Role = newRole;
        return Result.Success();
    }

    public Result Remove()
    {
        LeftDate = DateTime.UtcNow;
        IsActive = false;
        return Result.Success();
    }

    public Result Restore(DepartmentMemberRole? newRole = null)
    {
        LeftDate = null;
        IsActive = true;
        if (newRole.HasValue)
        {
            Role = newRole.Value;
        }
        return Result.Success();
    }
}

