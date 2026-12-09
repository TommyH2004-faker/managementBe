using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

namespace EnterpriseTaskManagement.Application.Abstractions.Authorization;

public enum ProjectAction
{
    View,
    Create,
    Update,
    Delete,
    ChangeStatus,
    ManageMembers
}

public interface IProjectAccessService
{
    IQueryable<Project> ApplyScope(IQueryable<Project> query);

    Task<bool> CanAccessAsync(
        Guid projectId,
        ProjectAction action,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra người gọi phải là Admin, Quản lý dự án (PM) hoặc thành viên đang hoạt động của dự án.
    /// </summary>
    Task<Result> EnsureMemberOrManagerAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra một userId/employeeId bất kỳ có phải là thành viên đang hoạt động hoặc PM của dự án không.
    /// </summary>
    Task<bool> IsMemberOrManagerAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra xem userId chỉ giữ vai trò Chỉ xem (Viewer) trong dự án (không phải PM/Trưởng phòng).
    /// </summary>
    Task<bool> IsViewerOnlyAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra thống nhất xem userId có phải Quản lý dự án (PM hợp lệ) hoặc Trưởng phòng chủ quản của đúng projectId không
    /// (áp dụng R2, R3, R5 tại thời điểm thao tác).
    /// </summary>
    Task<bool> IsProjectManagerAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Nguồn chân lý duy nhất (R1, R2): Kiểm tra userId có đủ điều kiện làm Quản lý dự án (PM) của phòng ban departmentId không.
    /// Điều kiện: Tài khoản active có userId + thuộc phòng ban departmentId (active) + là Trưởng phòng hoặc có chức vụ cấp Quản lý/Leader trong chính phòng ban đó.
    /// </summary>
    Task<bool> IsEligibleProjectManagerAsync(
        Guid userId,
        Guid departmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra userId có phải Trưởng phòng hiện tại của departmentId không.
    /// </summary>
    Task<bool> IsDepartmentHeadAsync(
        Guid userId,
        Guid departmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra PM hiện tại của dự án (Project.ManagerId) có còn hợp lệ theo IsEligibleProjectManagerAsync không (Mục 2.2 & 2.3).
    /// </summary>
    Task<bool> IsProjectManagerValidAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetTaskProjectIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetAttachmentProjectIdAsync(
        Guid attachmentId,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetChecklistProjectIdAsync(
        Guid checklistId,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetChecklistItemProjectIdAsync(
        Guid checklistItemId,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetCommentProjectIdAsync(
        Guid commentId,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetLabelProjectIdAsync(
        Guid labelId,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetDependencyProjectIdAsync(
        Guid dependencyId,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetWorkLogProjectIdAsync(
        Guid workLogId,
        CancellationToken cancellationToken = default);

    Task<bool> CanWriteAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}
