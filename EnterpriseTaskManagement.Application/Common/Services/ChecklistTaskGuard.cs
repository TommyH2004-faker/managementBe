using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Common.Services;

/// <summary>
/// Quy tắc nghiệp vụ dùng chung cho Checklist & CheckItem:
/// 1. Khóa mọi thao tác chỉnh sửa Checklist/CheckItem (kể cả qua AI) khi Task đang ở trạng thái Done.
/// 2. Tính trạng thái hoàn thành tổng thể của Checklist (chỉ Completed khi có ít nhất 1 mục active và 100% mục active đã hoàn thành).
/// </summary>
public static class ChecklistTaskGuard
{
    public const string LockedWhenDoneCode = "Task.ChecklistLockedWhenDone";

    public const string LockedWhenDoneMessage =
        "Công việc đã hoàn thành. Vui lòng mở lại công việc trước khi chỉnh sửa Checklist.";

    public static Error LockedWhenDoneError => new(
        LockedWhenDoneCode,
        LockedWhenDoneMessage,
        ErrorType.Validation);

    public static async Task<Result<TaskItem?>> EnsureTaskEditableAsync(
        ITaskItemRepository? taskRepository,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        if (taskRepository is null)
            return Result.Success<TaskItem?>(null);

        var task = await taskRepository.GetByIdAsync(taskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure<TaskItem?>(CommonErrors.NotFound);

        if (task.Status == TaskStatusEnum.Done)
            return Result.Failure<TaskItem?>(LockedWhenDoneError);

        return Result.Success<TaskItem?>(task);
    }

    public static bool IsChecklistAggregateCompleted(IEnumerable<ChecklistItem> items)
    {
        var activeItems = items.Where(i => !i.IsDeleted).ToList();
        return activeItems.Count > 0 && activeItems.All(i => i.IsCompleted);
    }
}
