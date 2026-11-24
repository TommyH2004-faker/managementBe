using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Application.Common.Services;

public sealed class WipLimitChecker : IWipLimitChecker
{
    private readonly ITaskItemRepository _taskItemRepository;

    public WipLimitChecker(ITaskItemRepository taskItemRepository)
    {
        _taskItemRepository = taskItemRepository;
    }

    public async Task<Result> EnsureCanAddAsync(
        KanbanColumn column,
        int additionalCount = 1,
        Guid? excludeTaskId = null,
        CancellationToken cancellationToken = default)
    {
        if (column.WipLimit <= 0)
            return Result.Success();

        var currentCount = await _taskItemRepository.CountTasksInColumnExcludingAsync(
            column.Id,
            excludeTaskId,
            cancellationToken);

        return EnsureWithinLimit(column, currentCount + additionalCount);
    }

    public Result EnsureWithinLimit(KanbanColumn column, int projectedTotalCount)
    {
        if (column.WipLimit <= 0)
            return Result.Success();

        if (projectedTotalCount > column.WipLimit)
        {
            return Result.Failure(new Error(
                "Task.WipLimitExceeded",
                $"Cột '{column.Name}' đã đạt giới hạn công việc tối đa (WIP Limit: {column.WipLimit}). Vui lòng hoàn thành hoặc chuyển bớt công việc trước.",
                ErrorType.Validation));
        }

        return Result.Success();
    }
}
