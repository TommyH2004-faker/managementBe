using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectList;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

/// <summary>
/// Repository cho Project — chỉ expose đúng những gì CQRS handlers cần.
/// </summary>
public interface IProjectRepository
{
    // ── Write ────────────────────────────────────────────────────────────────
    /// <summary>Add project mới (chưa SaveChanges).</summary>
    Task AddAsync(Project project, CancellationToken cancellationToken = default);

    // ── Existence checks ─────────────────────────────────────────────────────
    /// <summary>Kiểm tra code dự án đã tồn tại chưa.</summary>
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>Kiểm tra project tồn tại theo Id.</summary>
    Task<bool> ExistsAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<ProjectMember?> GetMemberAsync(
    Guid projectId,
    Guid userId,
    CancellationToken cancellationToken = default);
    Task<List<ProjectMember>> GetMembersByProjectIdAsync(
    Guid projectId,
    CancellationToken cancellationToken = default);
    // ── Entity load (để gọi domain methods) ──────────────────────────────────
    /// <summary>Load Project entity để gọi domain methods và save.</summary>
    Task<Project?> GetByIdAsync(Guid projectId, CancellationToken cancellationToken = default);

    // ── Read — projections ───────────────────────────────────────────────────
    /// <summary>Chi tiết project (bao gồm members, milestones, boards).</summary>
    Task<ProjectDetail?> GetDetailAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Danh sách project có phân trang + filter.</summary>
    Task<ProjectPage> GetPageAsync(ProjectListQuery query, CancellationToken cancellationToken = default);

    /// <summary>Thống kê tổng hợp của project.</summary>
    Task<ProjectStatistics?> GetStatisticsAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Tiến độ hoàn thành project (tasks + milestones).</summary>
    Task<ProjectProgress?> GetProgressAsync(Guid projectId, CancellationToken cancellationToken = default);
    /// <summary>Kiểm tra user có đang là quản lý của dự án nào không.</summary>
    Task<bool> HasProjectsManagedByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task AddMemberAsync(ProjectMember member, CancellationToken cancellationToken);
    Task<int> CountAsync(CancellationToken cancellationToken);
}