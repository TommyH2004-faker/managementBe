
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
    /// Chỉ true khi hệ thống phân quyền xác nhận
    /// tài khoản được phép xem toàn bộ dữ liệu dự án.
    /// Không đồng nghĩa đơn thuần với IsAdmin.
    /// </summary>
    public bool CanAccessAllProjects { get; init; }

    /// <summary>
    /// Tài khoản có quyền truy cập toàn doanh nghiệp
    /// theo chính sách phân quyền hiện hành.
    /// </summary>
    public bool CanAccessAllDepartments { get; init; }
}
