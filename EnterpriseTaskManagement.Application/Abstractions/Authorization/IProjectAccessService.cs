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
    /// Kiểm tra thống nhất xem userId có phải Quản lý dự án (PM) của đúng projectId không
    /// (hỗ trợ cả trường hợp Projects.ManagerId lưu UserId hoặc EmployeeProfile.Id).
    /// </summary>
    Task<bool> IsProjectManagerAsync(
        Guid projectId,
        Guid userId,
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
