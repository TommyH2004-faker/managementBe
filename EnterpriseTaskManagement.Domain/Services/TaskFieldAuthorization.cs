namespace EnterpriseTaskManagement.Domain.Services;

/// <summary>
/// Phân quyền theo trường / nhóm thao tác trên công việc (một nguồn chân lý duy nhất):
/// - Nhóm "Nội dung &amp; lịch" (ContentAndSchedule): Chỉ Admin, Quản lý dự án (PM) hoặc Người giao việc (Reporter).
/// - Nhóm "Làm việc" (WorkExecution): Mọi thành viên hợp lệ của dự án (Assignee, Member, Reporter, PM, Admin).
/// </summary>
public static class TaskFieldAuthorization
{
    /// <summary>Nhóm "Nội dung &amp; lịch": chỉ Admin / PM / Reporter.</summary>
    public static readonly IReadOnlyList<string> ContentAndScheduleFields =
    [
        "Title",
        "Description",
        "Priority",
        "StartDate",
        "DueDate",
        "Assignees"
    ];

    /// <summary>Nhóm "Làm việc": mọi thành viên dự án đều được thao tác.</summary>
    public static readonly IReadOnlyList<string> WorkExecutionActions =
    [
        "MoveColumn",
        "Checklist",
        "WorkLog",
        "Comment",
        "Attachment"
    ];

    public static bool CanManageContentAndSchedule(
        bool isAdmin,
        bool isProjectManager,
        bool isReporter)
        => isAdmin || isProjectManager || isReporter;

    public static bool CanExecuteWork(bool isProjectMemberOrManagerOrAdmin)
        => isProjectMemberOrManagerOrAdmin;

    public static IReadOnlyList<string> GetForbiddenContentFields(
        string currentTitle,
        string? currentDescription,
        object currentPriority,
        DateTime? currentStartDate,
        DateTime? currentDueDate,
        string requestedTitle,
        string requestedDescription,
        object requestedPriority,
        DateTime? requestedStartDate,
        DateTime? requestedDueDate)
    {
        var forbidden = new List<string>();
        if (!string.Equals(requestedTitle, currentTitle, StringComparison.Ordinal))
            forbidden.Add("tiêu đề");
        if (!string.Equals(requestedDescription, currentDescription ?? string.Empty, StringComparison.Ordinal))
            forbidden.Add("mô tả");
        if (!Equals(requestedPriority, currentPriority))
            forbidden.Add("độ ưu tiên");
        if (requestedStartDate != currentStartDate)
            forbidden.Add("ngày bắt đầu");
        if (requestedDueDate != currentDueDate)
            forbidden.Add("hạn chót");
        return forbidden;
    }
}
