namespace EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

/// <summary>
/// Phạm vi dữ liệu được phép truy cập của tài khoản hiện tại.
/// Không nhận dữ liệu phân quyền từ Gemini.
/// </summary>
public sealed record AIDataScope
{
    public Guid UserId { get; init; }

    public Guid? EmployeeId { get; init; }

    public Guid? DepartmentId { get; init; }

    /// <summary>
    /// Danh sách dự án đã được Backend xác nhận quyền truy cập.
    /// </summary>
    public IReadOnlyCollection<Guid> AllowedProjectIds { get; init; }
        = Array.Empty<Guid>();

    /// <summary>
    /// Danh sách phòng ban được phép truy cập.
    /// </summary>
    public IReadOnlyCollection<Guid> AllowedDepartmentIds { get; init; }
        = Array.Empty<Guid>();

    /// <summary>
    /// Danh sách dự án do tài khoản này trực tiếp làm Quản lý (Project Manager).
    /// </summary>
    public IReadOnlyCollection<Guid> ManagedProjectIds { get; init; }
        = Array.Empty<Guid>();

    /// <summary>
    /// Danh sách phòng ban do tài khoản này trực tiếp làm Trưởng phòng (Department Manager).
    /// </summary>
    public IReadOnlyCollection<Guid> ManagedDepartmentIds { get; init; }
        = Array.Empty<Guid>();

    public bool IsAdmin { get; init; }

    public bool IsProjectManager { get; init; }

    public bool IsDepartmentManager { get; init; }

    /// <summary>
    /// Chỉ true khi hệ thống phân quyền xác nhận
    /// tài khoản được phép xem toàn bộ dữ liệu dự án.
    /// </summary>
    public bool CanAccessAllProjects { get; init; }

    /// <summary>
    /// Tài khoản có quyền truy cập toàn doanh nghiệp
    /// theo chính sách phân quyền hiện hành.
    /// </summary>
    public bool CanAccessAllDepartments { get; init; }
}
