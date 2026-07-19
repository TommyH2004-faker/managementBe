namespace EnterpriseTaskManagement.Domain.Entities.Kanban.Enums;

/// <summary>
/// Loại bảng Kanban.
/// </summary>
public enum BoardType
{
    /// <summary>
    /// Bảng mặc định của dự án.
    /// </summary>
    Project = 1,

    /// <summary>
    /// Bảng của cá nhân.
    /// </summary>
    Personal = 2,

    /// <summary>
    /// Bảng của phòng ban.
    /// </summary>
    Department = 3,

    /// <summary>
    /// Bảng dùng chung.
    /// </summary>
    Shared = 4
}