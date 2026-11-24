using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Kanban;

namespace EnterpriseTaskManagement.Application.Common.Services;

public interface IWipLimitChecker
{
    /// <summary>
    /// Kiểm tra giới hạn WIP của cột Kanban.
    /// Dùng chung cho CreateTask, MoveTask và BulkImportTasks.
    /// </summary>
    Task<Result> EnsureCanAddAsync(
        KanbanColumn column,
        int additionalCount = 1,
        Guid? excludeTaskId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra WIP thuần (không truy vấn DB) khi caller đã có số lượng hiện tại (dùng cho batch BulkImport).
    /// </summary>
    Result EnsureWithinLimit(KanbanColumn column, int projectedTotalCount);
}
