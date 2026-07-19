namespace EnterpriseTaskManagement.Domain.Entities.ProjectManagement.Enums;

/// <summary>
/// Vai trò của thành viên trong dự án.
/// </summary>
public enum ProjectMemberRole
{
    /// <summary>
    /// Quản lý dự án.
    /// </summary>
    ProjectManager = 1,

    /// <summary>
    /// Trưởng nhóm.
    /// </summary>
    TeamLeader = 2,

    /// <summary>
    /// Lập trình viên.
    /// </summary>
    Developer = 3,

    /// <summary>
    /// Kiểm thử.
    /// </summary>
    Tester = 4,

    /// <summary>
    /// Đảm bảo chất lượng.
    /// </summary>
    QA = 5,

    /// <summary>
    /// Thiết kế UI/UX.
    /// </summary>
    Designer = 6,

    /// <summary>
    /// Business Analyst.
    /// </summary>
    BusinessAnalyst = 7,

    /// <summary>
    /// DevOps.
    /// </summary>
    DevOps = 8,

    /// <summary>
    /// Product Owner.
    /// </summary>
    ProductOwner = 9,

    /// <summary>
    /// Stakeholder.
    /// </summary>
    Stakeholder = 10,

    /// <summary>
    /// Chỉ được xem.
    /// </summary>
    Viewer = 11
}