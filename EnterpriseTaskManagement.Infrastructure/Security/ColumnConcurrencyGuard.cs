using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Security;

/// <summary>
/// Cài đặt IColumnConcurrencyGuard trên tầng Infrastructure:
/// - PostgreSQL (Relational): bọc trong CreateExecutionStrategy(), dọn ChangeTracker trước mỗi lượt retry,
///   mở transaction và khóa các cột theo thứ tự Id tăng dần bằng SELECT ... FOR UPDATE, sau đó Commit.
/// - Non-relational (unit test dùng InMemory): bỏ qua BeginTransaction và raw SQL, thực thi trực tiếp callback.
/// </summary>
public sealed class ColumnConcurrencyGuard : IColumnConcurrencyGuard
{
    private readonly ApplicationDbContext _db;

    public ColumnConcurrencyGuard(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Result> ExecuteWithColumnLocksAsync(
        IEnumerable<Guid> columnIds,
        Func<CancellationToken, Task<Result>> work,
        CancellationToken cancellationToken = default)
    {
        var wrapped = await ExecuteWithColumnLocksAsync<bool>(
            columnIds,
            async ct =>
            {
                var r = await work(ct);
                return r.IsSuccess ? Result.Success(true) : Result.Failure<bool>(r.Error);
            },
            cancellationToken);

        return wrapped.IsSuccess ? Result.Success() : Result.Failure(wrapped.Error);
    }

    public async Task<Result<T>> ExecuteWithColumnLocksAsync<T>(
        IEnumerable<Guid> columnIds,
        Func<CancellationToken, Task<Result<T>>> work,
        CancellationToken cancellationToken = default)
    {
        // Sắp xếp Id tăng dần để mọi luồng đồng thời luôn khóa theo cùng 1 thứ tự -> tránh deadlock
        var orderedIds = columnIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .OrderBy(id => id)
            .ToList();

        if (!_db.Database.IsRelational())
        {
            return await work(cancellationToken);
        }

        // PostgreSQL: bọc trong ExecutionStrategy để an toàn khi bật EnableRetryOnFailure
        var strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            // Bắt buộc xóa ChangeTracker mỗi lượt thực thi/retry để không dùng dữ liệu cũ
            _db.ChangeTracker.Clear();

            var hasAmbientTransaction = _db.Database.CurrentTransaction is not null;
            await using var tx = hasAmbientTransaction
                ? null
                : await _db.Database.BeginTransactionAsync(cancellationToken);

            foreach (var colId in orderedIds)
            {
                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $"""SELECT 1 FROM "KanbanColumns" WHERE "Id" = {colId} FOR UPDATE""",
                    cancellationToken);
            }

            var result = await work(cancellationToken);
            if (result.IsFailure)
            {
                if (tx is not null)
                    await tx.RollbackAsync(cancellationToken);
                return result;
            }

            if (tx is not null)
                await tx.CommitAsync(cancellationToken);

            return result;
        });
    }
}
