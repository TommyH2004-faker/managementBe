namespace EnterpriseTaskManagement.Domain.Enums.AuditEnum;

/// <summary>
/// Loại đối tượng được tác động trong hệ thống.
/// </summary>
public enum AuditEntityType
{
    // ──────────────────────────────────────────────────────────────
    // IDENTITY / TÀI KHOẢN
    // ──────────────────────────────────────────────────────────────

    /// <summary>Tài khoản người dùng hệ thống.</summary>
    User = 1,

    /// <summary>Hồ sơ nhân viên.</summary>
    Employee = 2,

    // ──────────────────────────────────────────────────────────────
    // TỔ CHỨC
    // ──────────────────────────────────────────────────────────────

    /// <summary>Phòng ban.</summary>
    Department = 3,

    /// <summary>Chức vụ.</summary>
    Position = 4,

    // ──────────────────────────────────────────────────────────────
    // DỰ ÁN
    // ──────────────────────────────────────────────────────────────

    /// <summary>Dự án.</summary>
    Project = 5,

    /// <summary>Mốc tiến độ dự án.</summary>
    Milestone = 6,

    // ──────────────────────────────────────────────────────────────
    // CÔNG VIỆC
    // ──────────────────────────────────────────────────────────────

    /// <summary>Công việc (task).</summary>
    Task = 7,

    /// <summary>Bình luận task.</summary>
    Comment = 8,

    /// <summary>File đính kèm task.</summary>
    Attachment = 9,

    // ──────────────────────────────────────────────────────────────
    // GIAO TIẾP
    // ──────────────────────────────────────────────────────────────

    /// <summary>Cuộc hội thoại.</summary>
    Conversation = 10,

    /// <summary>Tin nhắn.</summary>
    Message = 11,

    /// <summary>Thông báo.</summary>
    Notification = 12,

    // ──────────────────────────────────────────────────────────────
    // PHÂN QUYỀN / BẢO MẬT
    // ──────────────────────────────────────────────────────────────

    /// <summary>Vai trò (Role).</summary>
    Role = 13,

    /// <summary>Quyền hạn (Permission).</summary>
    Permission = 14,

    /// <summary>Liên kết Role–Permission.</summary>
    RolePermission = 15,

    /// <summary>Liên kết User–Role.</summary>
    UserRole = 16,

    // ──────────────────────────────────────────────────────────────
    // THÀNH VIÊN
    // ──────────────────────────────────────────────────────────────

    /// <summary>Thành viên dự án.</summary>
    ProjectMember = 17,

    /// <summary>Gán nhân viên cho task.</summary>
    TaskAssignment = 18,

    // ──────────────────────────────────────────────────────────────
    // THIẾT LẬP BẢO MẬT
    // ──────────────────────────────────────────────────────────────

    /// <summary>Thiết lập bảo mật hệ thống.</summary>
    SecuritySetting = 19
}