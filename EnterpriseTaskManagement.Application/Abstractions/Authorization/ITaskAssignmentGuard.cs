using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Abstractions.Authorization;

public interface ITaskAssignmentGuard
{
    /// <summary>
    /// Kiểm tra quyền thêm mới người thực hiện vào công việc (khi tạo mới hoặc phân công thêm).
    /// Chỉ kiểm tra các ID thực sự được thêm mới; không chặn các thành viên đã được giao từ trước.
    /// </summary>
    Task<Result> ValidateAddAssigneesAsync(
        Guid projectId,
        Guid actorUserId,
        bool actorIsAdmin,
        IEnumerable<Guid> targetAssigneeIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra quyền gỡ người thực hiện đang có trên công việc.
    /// Employee chỉ được gỡ chính mình hoặc người do chính mình thêm vào (AssignedBy == actorUserId).
    /// </summary>
    Task<Result> ValidateRemoveAssignmentsAsync(
        Guid projectId,
        Guid actorUserId,
        bool actorIsAdmin,
        IEnumerable<TaskAssignment> assignmentsToRemove,
        CancellationToken cancellationToken = default);
}
