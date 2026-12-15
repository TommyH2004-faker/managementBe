using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Application.Common.Services;

/// <summary>
/// Dịch vụ dùng chung để điều phối Transaction + Khóa dòng cột Kanban (SELECT ... FOR UPDATE trên PostgreSQL)
/// nhằm chống tranh chấp đồng thời (vượt WIP, đổi cột song song, duyệt/từ chối trùng).
/// Trên EF Core InMemory sẽ tự động bỏ qua BeginTransaction và raw SQL, dùng khóa đồng bộ theo cột trong bộ nhớ.
/// </summary>
public interface IColumnConcurrencyGuard
{
    Task<Result> ExecuteWithColumnLocksAsync(
        IEnumerable<Guid> columnIds,
        Func<CancellationToken, Task<Result>> work,
        CancellationToken cancellationToken = default);

    Task<Result<T>> ExecuteWithColumnLocksAsync<T>(
        IEnumerable<Guid> columnIds,
        Func<CancellationToken, Task<Result<T>>> work,
        CancellationToken cancellationToken = default);
}
