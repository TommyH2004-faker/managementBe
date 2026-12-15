using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Application.Common.Services;

/// <summary>
/// Kết quả đánh giá phân quyền hợp nhất cho 1 người dùng trên 1 công việc cụ thể.
/// Nguồn chân lý duy nhất (Single Source of Truth) cho toàn bộ Backend Task Handlers và TaskDetailResponse.
/// </summary>
public sealed record TaskActorPermissions(
    bool IsAdmin,
    bool IsProjectManager,
    bool IsViewerOnly,
    bool IsMemberOrManager,
    bool IsReporter,
    bool IsAssignee,
    bool HasActiveAssignees)
{
    /// <summary>Quản lý người thực hiện (gán / đổi / gỡ): chỉ Admin, Trưởng phòng/PM dự án, hoặc Người tạo việc (Reporter).</summary>
    public bool CanManageAssignees =>
        !IsViewerOnly && (IsAdmin || IsProjectManager || IsReporter);

    /// <summary>Sửa tiêu đề, mô tả, độ ưu tiên, ngày bắt đầu, hạn chót: chỉ Admin, Trưởng phòng/PM dự án, hoặc Người tạo việc.</summary>
    public bool CanManageContentAndSchedule =>
        !IsViewerOnly && (IsAdmin || IsProjectManager || IsReporter);

    /// <summary>Kéo chuyển cột tiến độ: Admin, Trưởng phòng/PM dự án, Người được giao việc, hoặc Người tạo việc (nếu việc chưa có ai nhận hoặc chính mình làm).</summary>
    public bool CanMoveTask =>
        !IsViewerOnly && (
            IsAdmin ||
            IsProjectManager ||
            (IsMemberOrManager && (IsAssignee || (IsReporter && !HasActiveAssignees))));

    /// <summary>Thực thi chi tiết công việc (Checklist, gắn/gỡ Nhãn, tải Tệp đính kèm): Admin, Trưởng phòng/PM dự án, Người tạo việc, hoặc Người được giao việc.</summary>
    public bool CanExecuteTask =>
        !IsViewerOnly && (
            IsAdmin ||
            IsProjectManager ||
            (IsMemberOrManager && (IsReporter || IsAssignee)));

    /// <summary>Bình luận trao đổi trong công việc: mọi thành viên dự án trừ vai trò Chỉ xem (Viewer).</summary>
    public bool CanComment =>
        !IsViewerOnly && (IsAdmin || IsProjectManager || IsMemberOrManager);

    /// <summary>Phê duyệt, yêu cầu sửa lại, mở lại việc Hoàn thành, xóa việc: chỉ Admin hoặc Trưởng phòng/PM dự án.</summary>
    public bool CanApproveReview => IsAdmin || IsProjectManager;
    public bool CanDeleteTask => IsAdmin || IsProjectManager;
}

/// <summary>
/// Guard phân quyền công việc dùng chung để đảm bảo mọi API (Assign, Move, Checklist, Label, Attachment, Comment)
/// đều tuân thủ đúng 1 ma trận nghiệp vụ duy nhất.
/// </summary>
public static class TaskPermissionGuard
{
    public static async Task<TaskActorPermissions> EvaluateAsync(
        TaskItem task,
        ICurrentUser currentUser,
        IProjectAccessService projectAccessService,
        CancellationToken cancellationToken = default,
        bool? knownMemberOrManager = null)
    {
        var isAdmin = currentUser.IsAdmin;
        var currentUserId = currentUser.UserId;
        var currentEmployeeId = currentUser.EmployeeId;

        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
        {
            return new TaskActorPermissions(
                IsAdmin: isAdmin,
                IsProjectManager: false,
                IsViewerOnly: !isAdmin,
                IsMemberOrManager: isAdmin,
                IsReporter: false,
                IsAssignee: false,
                HasActiveAssignees: task.Assignees.Any(a => a.IsActive));
        }

        var uid = currentUserId.Value;
        var isProjectManager = await projectAccessService.IsProjectManagerAsync(task.ProjectId, uid, cancellationToken);
        var isViewerOnly = !isAdmin && !isProjectManager &&
            await projectAccessService.IsViewerOnlyAsync(task.ProjectId, uid, cancellationToken);
        var isMemberOrManager = isAdmin || isProjectManager ||
            (knownMemberOrManager ?? await projectAccessService.IsMemberOrManagerAsync(task.ProjectId, uid, cancellationToken));

        var actorIds = new HashSet<Guid> { uid };
        if (currentEmployeeId.HasValue && currentEmployeeId.Value != Guid.Empty)
            actorIds.Add(currentEmployeeId.Value);

        var isReporter = task.ReporterId != Guid.Empty && actorIds.Contains(task.ReporterId);

        // Ưu tiên truy vấn trực tiếp bảng TaskAssignments theo TaskId (tránh phụ thuộc shadow FK TaskItemId của navigation Assignees),
        // đồng thời vẫn gộp với task.Assignees in-memory (hỗ trợ unit test mock không có DB).
        var dbStatus = await projectAccessService.GetTaskAssignmentStatusAsync(task.Id, uid, cancellationToken);
        var activeAssignees = task.Assignees.Where(a => a.IsActive).ToList();
        var hasActiveAssignees = (dbStatus?.HasActiveAssignees ?? false) || activeAssignees.Count > 0;
        var isAssignee = (dbStatus?.IsAssignee ?? false) || activeAssignees.Any(a => actorIds.Contains(a.EmployeeId));

        return new TaskActorPermissions(
            IsAdmin: isAdmin,
            IsProjectManager: isProjectManager,
            IsViewerOnly: isViewerOnly,
            IsMemberOrManager: isMemberOrManager,
            IsReporter: isReporter,
            IsAssignee: isAssignee,
            HasActiveAssignees: hasActiveAssignees);
    }

    public static Error ViewerForbidden(string actionDescription) => new(
        "Task.ViewerForbidden",
        $"Thành viên có quyền Chỉ xem không thể {actionDescription}.",
        ErrorType.Forbidden);

    public static Error ManageAssigneesForbidden => new(
        "Task.AssignForbidden",
        "Chỉ Quản lý dự án, Trưởng phòng chủ quản, Người tạo công việc hoặc Quản trị viên mới có quyền phân công người thực hiện.",
        ErrorType.Forbidden);

    public static Error MoveTaskForbidden => new(
        "Task.MoveForbidden",
        "Chỉ người được giao thực hiện, Quản lý dự án, Trưởng phòng chủ quản hoặc Quản trị viên mới có quyền di chuyển trạng thái công việc này.",
        ErrorType.Forbidden);

    public static Error ExecuteTaskForbidden(string actionDescription) => new(
        "Task.ExecutionForbidden",
        $"Chỉ người được giao thực hiện, Người tạo công việc, Quản lý dự án hoặc Quản trị viên mới có quyền {actionDescription}.",
        ErrorType.Forbidden);

    public static Error CommentForbidden => new(
        "Task.CommentForbidden",
        "Chỉ thành viên dự án (không phải quyền Chỉ xem) mới có thể bình luận trong công việc này.",
        ErrorType.Forbidden);
}
