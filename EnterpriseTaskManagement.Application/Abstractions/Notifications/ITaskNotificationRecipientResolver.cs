namespace EnterpriseTaskManagement.Application.Abstractions.Notifications;

public interface ITaskNotificationRecipientResolver
{
    Task<IReadOnlyCollection<Guid>> ResolveAsync(
        Guid taskId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy danh sách UserId của các Assignee đang active của Task (thuộc thành viên active của dự án, trừ actorUserId).
    /// Dùng cho TASK_APPROVED, TASK_REJECTED, TASK_REOPENED.
    /// </summary>
    Task<IReadOnlyCollection<Guid>> ResolveActiveAssigneesAsync(
        Guid taskId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy UserId của Quản lý dự án (PM) của đúng Project chứa Task (trả null nếu PM chính là actorUserId).
    /// Dùng cho TASK_SUBMITTED_FOR_REVIEW.
    /// </summary>
    Task<Guid?> ResolveProjectManagerUserIdAsync(
        Guid taskId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
}
