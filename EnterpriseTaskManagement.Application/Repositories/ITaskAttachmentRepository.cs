using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;
public interface ITaskAttachmentRepository
{
    Task<TaskAttachment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskAttachment>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TaskAttachment attachment,
        CancellationToken cancellationToken = default);

    Task<long> GetTotalStorageByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    /// <summary>Lấy danh sách tệp phân trang cho trang "Tệp".</summary>
    Task<PagedList<TaskAttachmentResponse>> GetPagedAsync(
        AttachmentFilter filter,
        CancellationToken cancellationToken = default);
}
 
        public enum AttachmentSortBy
        {
            UploadedAt,
            OriginalFileName,
            FileSize
        }
        
        /// <summary>Chỉ gồm các trường có trong TaskAttachment.</summary>
        public sealed record AttachmentFilter(
            string? Keyword,          // tìm theo OriginalFileName
            Guid? TaskId,
            Guid? UploadedBy,
            string? ContentType,      // vd: "image/", "application/pdf"
            DateTime? UploadedFrom,
            DateTime? UploadedTo,
            AttachmentSortBy SortBy,
            bool Descending,
            int PageNumber,
            int PageSize,
            Guid? ProjectId = null);