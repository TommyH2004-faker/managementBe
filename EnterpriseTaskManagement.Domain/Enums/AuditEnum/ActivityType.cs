namespace EnterpriseTaskManagement.Domain.Enums.AuditEnum;

/// <summary>
/// Loại hoạt động nghiệp vụ hiển thị cho người dùng.
/// LƯU Ý: không đổi/xoá giá trị số đã có vì đã lưu trong DB.
/// </summary>
public enum ActivityType
{
    // ── Nhóm chung (giữ nguyên, tương thích dữ liệu cũ) ──────────
    Project = 1,
    Task = 2,
    Comment = 3,
    Attachment = 4,
    Checklist = 5,
    Milestone = 6,
    Member = 7,
    Message = 8,

    // ── Task ─────────────────────────────────────────────────────
    TaskCreated = 9,
    TaskUpdated = 10,
    TaskMoved = 11,
    TaskAssigned = 12,
    TaskDeleted = 13,
    TaskApproved = 24,
    TaskRejected = 25,
    TaskReviewWithdrawn = 26,

    // ── Comment / Attachment / Label / Checklist ─────────────────
    CommentAdded = 14,
    CommentDeleted = 15,
    AttachmentAdded = 16,
    AttachmentDeleted = 17,
    LabelChanged = 18,
    ChecklistChanged = 19,

    // ── Project ──────────────────────────────────────────────────
    ProjectCreated = 20,
    ProjectUpdated = 21,
    ProjectStatusChanged = 22,
    ProjectMemberChanged = 23
}