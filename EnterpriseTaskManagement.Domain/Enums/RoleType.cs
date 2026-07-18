namespace EnterpriseTaskManagement.Domain.Entities.Identity.Enums;

/// <summary>
/// Built-in system roles.
/// </summary>
public enum RoleType
{
    SuperAdmin = 1, // super admin

    Administrator = 2, // administrator

    Director = 3, // giám đốc

    DepartmentManager = 4, // trưởng phòng

    TeamLeader = 5, // trưởng nhóm

    Employee = 6, // nhân viên

    Guest = 7  // khách 
}