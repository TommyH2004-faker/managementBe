using EnterpriseTaskManagement.Domain.Common.Interfaces;
using EnterpriseTaskManagement.Domain.Entities.Outbox;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IOutboxRepository
{
    /// <summary>
    /// Thêm Integration Event vào Outbox.
    /// </summary>
    Task AddAsync(
        Guid aggregateId,
        IIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default,
        string? correlationId = null);



    /// <summary>
    /// Lấy batch event và lock cho worker hiện tại.
    /// Tránh nhiều worker xử lý trùng.
    /// </summary>
    Task<IReadOnlyList<OutboxMessage>> ClaimBatchAsync(
        int batchSize,
        string workerId,
        CancellationToken cancellationToken = default);



    /// <summary>
    /// Đánh dấu event xử lý thành công.
    /// </summary>
    Task MarkAsProcessedAsync(
        Guid id,
        CancellationToken cancellationToken = default);



    /// <summary>
    /// Đánh dấu event lỗi + retry.
    /// </summary>
    Task MarkAsFailedAsync(
        Guid id,
        string error,
        CancellationToken cancellationToken = default);



    /// <summary>
    /// Lưu thay đổi.
    /// Dùng batch save thay vì save từng event.
    /// </summary>
    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);
}