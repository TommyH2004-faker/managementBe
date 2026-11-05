namespace EnterpriseTaskManagement.Domain.Enums.AuditEnum;

/// <summary>
/// Phân loại module nghiệp vụ được ghi nhật ký.
/// LƯU Ý: không đổi/xoá giá trị số đã có vì đã lưu trong DB.
/// </summary>
public enum AuditModule
{
    /// <summary>Quản lý nhân sự: nhân viên, phòng ban, chức vụ.</summary>
    HRM = 1,

    /// <summary>Quản lý dự án và công việc: project, task, thành viên dự án.</summary>
    ProjectManagement = 2,

    /// <summary>
    /// Quản lý quyền và tài khoản: user, role, permission, đổi/reset mật khẩu,
    /// thu hồi phiên. (GetSecurityLogsByUserAsync và GetRoleHistoryAsync lọc theo module này.)
    /// </summary>
    Security = 3,

    /// <summary>Đăng nhập / đăng xuất (hiện đang ghi qua LoginHistory và IAuditLogger).</summary>
    Authentication = 4,

    /// <summary>Hành động hệ thống tổng quát không thuộc module cụ thể.</summary>
    System = 5
}