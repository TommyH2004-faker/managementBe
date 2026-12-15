using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Common.Services;

public sealed record TaskColumnTransitionRequest(
    Guid TaskId,
    Guid TargetColumnId,
    int Position,
    uint? ExpectedVersion = null,
    bool IsReviewDecisionTransition = false,
    bool RequireReviewStatus = false,
    bool RequireManagerOrAdmin = false);

public sealed record TaskColumnTransitionOutcome(
    TaskItem Task,
    Project Project,
    Guid OldColumnId,
    TaskStatusEnum OldStatus,
    TaskStatusEnum NewStatus,
    string TargetColumnName,
    uint NewVersion,
    bool IsSelfApprovalByAdminOrPm,
    int IncompleteChecklistItemCount);

/// <summary>
/// Dịch vụ dùng chung xử lý chuyển cột công việc (MoveTask, ApproveReview, RejectReview, Reopen)
/// trong 1 transaction duy nhất: khóa cột trước -> đọc lại task -> kiểm tra cột nguồn/trạng thái/xmin/WIP -> lưu.
/// Tuyệt đối không phát SignalR/Notification bên trong transaction.
/// </summary>
public interface ITaskColumnTransitionService
{
    Task<Result<TaskColumnTransitionOutcome>> ExecuteTransitionAsync(
        TaskColumnTransitionRequest request,
        Func<TaskColumnTransitionOutcome, CancellationToken, Task>? onBeforeSave = null,
        CancellationToken cancellationToken = default);
}
