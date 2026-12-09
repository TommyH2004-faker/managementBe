namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class ProjectErrors
{
    public static readonly Error ProjectMemberAlreadyRemoved = new Error("ProjectMember.AlreadyRemoved", "Thành viên đã bị loại bỏ khỏi dự án");
    public static readonly Error ProjectMemberNotFound = new Error("ProjectMember.NotFound", "Thành viên không tồn tại");
    public static readonly Error ProjectMemberUserNotFound = new Error("ProjectMember.UserNotFound", "Người dùng không tồn tại");
    public static readonly Error ProjectMemberEmployeeNotFound = new Error("ProjectMember.EmployeeNotFound", "Nhân viên không tồn tại");
    public static readonly Error ProjectMemberDepartmentMismatch = new Error("ProjectMember.DepartmentMismatch", "Phòng ban không khớp");
    public static readonly Error ProjectMemberAlreadyExists = new Error("ProjectMember.AlreadyExists", "Thành viên đã tồn tại trong dự án");
    public static readonly Error ProjectNotFound = new Error("Project.NotFound", "Dự án không tồn tại", Enums.ErrorType.NotFound);
    public static readonly Error ProjectAccessDenied = new Error("Project.AccessDenied", "Bạn không còn là thành viên hoặc không có quyền truy cập dự án này.", Enums.ErrorType.Forbidden);
    public static readonly Error ProjectAlreadyExists = new Error("Project.AlreadyExists", "Dự án đã tồn tại");
    public static readonly Error ProjectCodeDuplicate = new Error("Project.CodeDuplicate", "Mã dự án đã tồn tại");
    public static readonly Error InvalidProjectStatus = new Error("Project.InvalidStatus", "Trạng thái dự án không hợp lệ");
    public static readonly Error ProjectInactive = new Error("Project.Inactive", "Dự án không hoạt động");
    public static readonly Error CannotDeleteActiveProject = new Error("Project.CannotDeleteActive", "Chỉ có thể xóa dự án đang ở trạng thái Đang lên kế hoạch hoặc Đã hủy. Với dự án đã chạy, vui lòng tạm dừng hoặc hủy trước khi xóa.");
    public static readonly Error InvalidDateRange = new Error("Project.InvalidDateRange", "Khoảng ngày không hợp lệ");
    public static readonly Error InvalidProjectAction = new Error("Project.InvalidAction", "Thao tác với dự án không hợp lệ");
    public static readonly Error ProjectNotWritable = new Error("Project.NotWritable", "Chỉ dự án đang hoạt động mới được phép ghi thay đổi");
    public static readonly Error StatusReasonRequired = new Error("Project.StatusReasonRequired", "Bắt buộc nhập lý do khi tạm dừng hoặc hủy dự án");
    public static readonly Error ReopenRequiresAdmin = new Error("Project.ReopenRequiresAdmin", "Chỉ Admin được mở lại dự án đã hoàn tất hoặc đã hủy", Enums.ErrorType.Forbidden);
    public static readonly Error BoardNotFound = new Error("Board.NotFound", "Bảng không tồn tại");
    public static readonly Error TaskNotFound = new Error("Task.NotFound", "Không tìm thấy công việc hoặc cột đích.");
}
 
public static class ProjectMemberErrors
{
    public static readonly Error MemberNotFound = new Error("ProjectMember.NotFound", "Thành viên không tồn tại");
    public static readonly Error MemberAlreadyExists = new Error("ProjectMember.AlreadyExists", "Thành viên đã tồn tại trong dự án");
    public static readonly Error CannotRemoveProjectManager = new Error("ProjectMember.CannotRemoveManager", "Không thể loại bỏ quản lý dự án");
    public static readonly Error InvalidRole = new Error("ProjectMember.InvalidRole", "Vai trò không hợp lệ");
    public static readonly Error InvalidProjectId = new Error("ProjectMember.InvalidProjectId", "Thông tin dự án không hợp lệ");
    public static readonly Error InvalidUserId = new Error("ProjectMember.InvalidUserId", "Thông tin người dùng không hợp lệ");
}
 
public static class ProjectMilestoneErrors
{
    public static readonly Error MilestoneNotFound = new Error("ProjectMilestone.NotFound", "Mốc không tồn tại");
    public static readonly Error MilestoneAlreadyCompleted = new Error("ProjectMilestone.AlreadyCompleted", "Mốc đã hoàn thành");
    public static readonly Error InvalidMilestoneStatus = new Error("ProjectMilestone.InvalidStatus", "Trạng thái mốc không hợp lệ");
    public static readonly Error InvalidProgressValue = new Error("ProjectMilestone.InvalidProgress", "Giá trị tiến độ không hợp lệ (0-100)");
}
 
public static class ProjectAttachmentErrors
{
    public static readonly Error AttachmentNotFound = new Error("ProjectAttachment.NotFound", "Tệp đính kèm không tồn tại");
    public static readonly Error FileTooLarge = new Error("ProjectAttachment.FileTooLarge", "Tệp quá lớn");
    public static readonly Error InvalidFileType = new Error("ProjectAttachment.InvalidFileType", "Loại tệp không được phép");
    public static readonly Error FileNotFound = new Error("ProjectAttachment.FileNotFound", "Không tìm thấy tệp");
    public static readonly Error CannotDeleteAttachment = new Error("ProjectAttachment.CannotDelete", "Không thể xóa tệp đính kèm");
}