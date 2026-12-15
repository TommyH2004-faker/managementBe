using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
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
/// 2. Kiểm tra phân quyền hợp nhất: chỉ Admin, Trưởng phòng/PM dự án, Người tạo việc hoặc Người được giao việc mới được thao tác Checklist (chặn Viewer và thành viên ngoài cuộc).
/// 3. Tính trạng thái hoàn thành tổng thể của Checklist (chỉ Completed khi có ít nhất 1 mục active và 100% mục active đã hoàn thành).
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
        CancellationToken cancellationToken,
        ICurrentUser? currentUser = null,
        IProjectAccessService? projectAccessService = null)
    {
        if (taskRepository is null)
            return Result.Success<TaskItem?>(null);

        var task = await taskRepository.GetByIdAsync(taskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure<TaskItem?>(CommonErrors.NotFound);

        if (task.Status == TaskStatusEnum.Done)
            return Result.Failure<TaskItem?>(LockedWhenDoneError);

        if (currentUser is not null && projectAccessService is not null)
        {
            var permissions = await TaskPermissionGuard.EvaluateAsync(
                task,
                currentUser,
                projectAccessService,
                cancellationToken);

            if (permissions.IsViewerOnly)
                return Result.Failure<TaskItem?>(TaskPermissionGuard.ViewerForbidden("chỉnh sửa danh sách kiểm tra"));

            if (!permissions.CanExecuteTask)
                return Result.Failure<TaskItem?>(TaskPermissionGuard.ExecuteTaskForbidden("chỉnh sửa danh sách kiểm tra của công việc này"));
        }

        return Result.Success<TaskItem?>(task);
    }

    public static bool IsChecklistAggregateCompleted(IEnumerable<ChecklistItem> items)
    {
        var activeItems = items.Where(i => !i.IsDeleted).ToList();
        return activeItems.Count > 0 && activeItems.All(i => i.IsCompleted);
    }
}
