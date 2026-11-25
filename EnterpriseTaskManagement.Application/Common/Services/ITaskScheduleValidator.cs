using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Common.Services;

public interface ITaskScheduleValidator
{
    /// <summary>
    /// Kiểm tra toàn bộ ràng buộc ngày tháng của công việc và trả về danh sách cảnh báo (nếu có):
    /// - StartDate &lt;= DueDate (chặn)
    /// - Không đặt DueDate trong quá khứ khi tạo/import (chặn)
    /// - Nằm trong [Project.StartDate, Project.EndDate] (chặn)
    /// - Ràng buộc cha-con (Subtask): cùng dự án, không vòng lặp (chặn); không chặn lệch ngày cha-con
    /// - Lệch ngày phụ thuộc Finish-to-Start (Predecessor.DueDate &gt; Successor.StartDate): chỉ trả cảnh báo (warnings), không chặn
    /// </summary>
    Task<Result<IReadOnlyList<string>>> ValidateTaskScheduleAsync(
        Project project,
        DateTime? startDate,
        DateTime? dueDate,
        bool rejectPastDueDate,
        Guid? currentTaskId = null,
        Guid? parentTaskId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra lệch ngày Finish-to-Start khi thêm quan hệ phụ thuộc: Predecessor.DueDate &gt; Successor.StartDate.
    /// Trả về thông điệp cảnh báo (không chặn), hoặc null nếu không có lệch ngày.
    /// </summary>
    string? CheckDependencyDateWarning(TaskItem predecessor, TaskItem successor);
}
