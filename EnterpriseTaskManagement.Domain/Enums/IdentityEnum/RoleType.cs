namespace EnterpriseTaskManagement.Domain.Enums.IdentityEnum;

/// <summary>
/// Built-in system roles.
/// </summary>
public enum RoleType
{
    Business = 0,

    SuperAdmin = 1,

    Administrator = 2, // administrator

    Director = 3, // giám đốc

    DepartmentManager = 4, // trưởng phòng

    TeamLeader = 5, // trưởng nhóm

    Employee = 6, // nhân viên

    Guest = 7  // khách 
    ,
    System = 100
}