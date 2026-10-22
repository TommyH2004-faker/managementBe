namespace EnterpriseTaskManagement.Domain.Enums.AuditEnum;

/// <summary>
/// Phân loại module nghiệp vụ được ghi nhật ký.
/// Mỗi module tương ứng với một nhóm chức năng lớn trong hệ thống.
/// </summary>
public enum AuditModule
{
    /// <summary>
    /// Quản lý nhân sự (Human Resource Management).
    /// Bao gồm: tạo/sửa/khóa tài khoản, chuyển phòng ban,
    /// thay đổi chức vụ, cập nhật thông tin nhân viên.
    /// </summary>
    HRM = 1,

    /// <summary>
    /// Quản lý dự án và công việc.
    /// Bao gồm: tạo/sửa/xóa task, thay đổi trạng thái/deadline/priority,
    /// gán hoặc bỏ gán nhân viên, thay đổi thành viên dự án.
    /// </summary>
    ProjectManagement = 2,

    /// <summary>
    /// Quản lý quyền và bảo mật.
    /// Bao gồm: gán/thu hồi role, thêm/xóa permission khỏi role,
    /// thay đổi chính sách phân quyền, thiết lập bảo mật.
    /// </summary>
    Security = 3,

    /// <summary>
    /// Xác thực và phiên đăng nhập.
    /// Bao gồm: đăng nhập, đăng xuất, đổi mật khẩu, reset mật khẩu.
    /// </summary>
    Authentication = 4,

    /// <summary>
    /// Hành động hệ thống tổng quát không thuộc module cụ thể.
    /// </summary>
    System = 5
}
