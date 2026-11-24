using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Common.Services;

public interface ITaskScheduleValidator
{
    /// <summary>
    /// Kiểm tra toàn bộ ràng buộc ngày tháng của công việc:
    /// - StartDate &lt;= DueDate
    /// - Không đặt DueDate trong quá khứ (khi tạo/import)
    /// - Nằm trong [Project.StartDate, Project.EndDate]
    /// - Ràng buộc cha-con (Subtask): cùng dự án, không vòng lặp, DueDate con &lt;= DueDate cha, DueDate cha &gt;= DueDate con
    /// - Ràng buộc phụ thuộc Finish-to-Start theo ngày: Predecessor.DueDate &lt;= Successor.StartDate
    /// </summary>
    Task<Result> ValidateTaskScheduleAsync(
        Project project,
        DateTime? startDate,
        DateTime? dueDate,
        bool rejectPastDueDate,
        Guid? currentTaskId = null,
        Guid? parentTaskId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra ràng buộc thời gian Finish-to-Start khi thêm quan hệ phụ thuộc: Predecessor.DueDate &lt;= Successor.StartDate.
    /// </summary>
    Result ValidateDependencyDates(TaskItem predecessor, TaskItem successor);
}
