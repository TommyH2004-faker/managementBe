namespace EnterpriseTaskManagement.Domain.Enums.AuditEnum;

/// <summary>
/// Hành động thực hiện trong hệ thống được ghi nhật ký kiểm toán.
/// </summary>
public enum AuditAction
{
    // ──────────────────────────────────────────────────────────────
    // CRUD CƠ BẢN
    // ──────────────────────────────────────────────────────────────

    /// <summary>Tạo mới bản ghi.</summary>
    Create = 1,

    /// <summary>Cập nhật bản ghi.</summary>
    Update = 2,

    /// <summary>Xóa mềm bản ghi.</summary>
    Delete = 3,

    /// <summary>Khôi phục bản ghi đã xóa.</summary>
    Restore = 4,

    // ──────────────────────────────────────────────────────────────
    // XÁC THỰC
    // ──────────────────────────────────────────────────────────────

    /// <summary>Đăng nhập hệ thống.</summary>
    Login = 5,

    /// <summary>Đăng xuất hệ thống.</summary>
    Logout = 6,

    /// <summary>Đổi mật khẩu.</summary>
    ChangePassword = 7,

    /// <summary>Reset mật khẩu.</summary>
    ResetPassword = 8,

    // ──────────────────────────────────────────────────────────────
    // PHÂN CÔNG / PHÊ DUYỆT
    // ──────────────────────────────────────────────────────────────

    /// <summary>Gán nhân viên vào task/dự án.</summary>
    Assign = 9,

    /// <summary>Phê duyệt.</summary>
    Approve = 10,

    /// <summary>Từ chối.</summary>
    Reject = 11,

    // ──────────────────────────────────────────────────────────────
    // XUẤT / NHẬP
    // ──────────────────────────────────────────────────────────────

    /// <summary>Xuất dữ liệu.</summary>
    Export = 12,

    /// <summary>Nhập dữ liệu.</summary>
    Import = 13,

    // ──────────────────────────────────────────────────────────────
    // QUẢN LÝ NHÂN SỰ (HRM)
    // ──────────────────────────────────────────────────────────────

    /// <summary>Khóa tài khoản nhân viên.</summary>
    LockAccount = 14,

    /// <summary>Mở khóa tài khoản nhân viên.</summary>
    UnlockAccount = 15,

    /// <summary>Chuyển nhân viên sang phòng ban khác.</summary>
    ChangeDepartment = 16,

    /// <summary>Thay đổi chức vụ nhân viên.</summary>
    ChangePosition = 17,

    /// <summary>Cập nhật thông tin cá nhân nhân viên.</summary>
    UpdateProfile = 18,

    /// <summary>Hủy kích hoạt tài khoản nhân viên.</summary>
    DeactivateAccount = 19,

    /// <summary>Kích hoạt lại tài khoản nhân viên.</summary>
    ActivateAccount = 20,

    // ──────────────────────────────────────────────────────────────
    // QUẢN LÝ DỰ ÁN / TASK
    // ──────────────────────────────────────────────────────────────

    /// <summary>Thay đổi deadline của task/dự án.</summary>
    ChangeDeadline = 21,

    /// <summary>Thay đổi độ ưu tiên của task.</summary>
    ChangePriority = 22,

    /// <summary>Thay đổi trạng thái của task/dự án.</summary>
    ChangeStatus = 23,

    /// <summary>Bỏ gán nhân viên khỏi task/dự án.</summary>
    Unassign = 24,

    /// <summary>Thêm thành viên vào dự án.</summary>
    AddMember = 25,

    /// <summary>Xóa thành viên khỏi dự án.</summary>
    RemoveMember = 26,

    /// <summary>Lưu trữ task/dự án.</summary>
    Archive = 27,

    /// <summary>Khôi phục task/dự án từ lưu trữ.</summary>
    Unarchive = 28,

    // ──────────────────────────────────────────────────────────────
    // QUẢN LÝ QUYỀN VÀ BẢO MẬT
    // ──────────────────────────────────────────────────────────────

    /// <summary>Gán role cho người dùng.</summary>
    AssignRole = 29,

    /// <summary>Thu hồi role khỏi người dùng.</summary>
    RevokeRole = 30,

    /// <summary>Thêm permission vào role.</summary>
    AddPermission = 31,

    /// <summary>Xóa permission khỏi role.</summary>
    RemovePermission = 32,

    /// <summary>Thay đổi chính sách phân quyền.</summary>
    ChangePolicy = 33,

    /// <summary>Thay đổi thiết lập bảo mật quan trọng.</summary>
    ChangeSecuritySetting = 34,

    /// <summary>Cấp quyền quản trị hệ thống.</summary>
    GrantAdminAccess = 35,

    /// <summary>Thu hồi quyền quản trị hệ thống.</summary>
    RevokeAdminAccess = 36
}