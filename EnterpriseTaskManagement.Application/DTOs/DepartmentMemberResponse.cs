using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;

namespace EnterpriseTaskManagement.Application.DTOs;

public class DepartmentMemberResponse
{
    public Guid Id { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid UserId { get; set; }
    public Guid? EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public DepartmentMemberRole Role { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public Guid? PositionId { get; set; }
    public string? PositionCode { get; set; }
    public string? PositionName { get; set; }
    public string UserStatus { get; set; } = "Active";
    public DateTime JoinedDate { get; set; }
    public DateTime? LeftDate { get; set; }
    public bool IsActive { get; set; }
}

public class AddDepartmentMemberRequest
{
    public Guid UserId { get; set; }
    public DepartmentMemberRole Role { get; set; } = DepartmentMemberRole.Member;
}

public class UpdateDepartmentMemberRoleRequest
{
    public DepartmentMemberRole Role { get; set; }
}

public class UpdateDepartmentMemberPositionRequest
{
    public Guid PositionId { get; set; }
}

