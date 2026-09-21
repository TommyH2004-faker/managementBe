using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class TaskItemRepository : ITaskItemRepository
{
    private readonly ApplicationDbContext _db;

    public TaskItemRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(
        TaskItem task,
        CancellationToken cancellationToken = default)
    {
        await _db.TaskItems.AddAsync(
            task,
            cancellationToken);
    }

    public Task<TaskItem?> GetByIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return _db.TaskItems
            .FirstOrDefaultAsync(
                x =>
                    x.Id == taskId &&
                    !x.IsDeleted,
                cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return _db.TaskItems
            .AnyAsync(
                x =>
                    x.Id == taskId &&
                    !x.IsDeleted,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TaskItem>> GetByBoardIdAsync(
        Guid boardId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .AsNoTracking()
            .Where(x =>
                x.BoardId == boardId &&
                !x.IsArchived &&
                !x.IsDeleted)
            .OrderBy(x => x.ColumnId)
            .ThenBy(x => x.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskItem>> GetByColumnIdAsync(
        Guid columnId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .Where(x =>
                x.ColumnId == columnId &&
                !x.IsArchived &&
                !x.IsDeleted)
            .OrderBy(x => x.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetNextPositionAsync(
        Guid columnId,
        CancellationToken cancellationToken = default)
    {
        var maxPosition = await _db.TaskItems
            .Where(x =>
                x.ColumnId == columnId &&
                !x.IsArchived &&
                !x.IsDeleted)
            .Select(x => (int?)x.Position)
            .MaxAsync(cancellationToken);

        return (maxPosition ?? -1) + 1;
    }

        public async Task<TaskItem?> ReorderAsync(
        Guid columnId,
        Guid taskId,
        int position,
        CancellationToken cancellationToken = default)
    {
        if (columnId == Guid.Empty ||
            taskId == Guid.Empty ||
            position < 0)
        {
            return null;
        }

        var task = await _db.TaskItems
            .FirstOrDefaultAsync(
                x =>
                    x.Id == taskId &&
                    !x.IsArchived &&
                    !x.IsDeleted,
                cancellationToken);

        if (task is null)
        {
            return null;
        }

        var sourceColumnId = task.ColumnId;

        // =========================================================
        // MOVE TRONG CÙNG COLUMN
        // =========================================================
        if (sourceColumnId == columnId)
        {
            var tasks = await _db.TaskItems
                .Where(x =>
                    x.ColumnId == columnId &&
                    !x.IsArchived &&
                    !x.IsDeleted)
                .OrderBy(x => x.Position)
                .ToListAsync(cancellationToken);

            // Loại task đang kéo ra khỏi danh sách
            tasks.Remove(task);

            // Không cho position vượt quá vị trí cuối cùng
            var reorderPosition = Math.Min(
                position,
                tasks.Count);

            // Chèn task vào vị trí mới
            tasks.Insert(
                reorderPosition,
                task);

            // Đánh lại toàn bộ position
            for (var index = 0; index < tasks.Count; index++)
            {
                tasks[index].SetPosition(index);
            }

            return task;
        }

        // =========================================================
        // MOVE SANG COLUMN KHÁC
        // =========================================================

        var sourceTasks = await _db.TaskItems
            .Where(x =>
                x.ColumnId == sourceColumnId &&
                x.Id != taskId &&
                !x.IsArchived &&
                !x.IsDeleted)
            .OrderBy(x => x.Position)
            .ToListAsync(cancellationToken);

        var destinationTasks = await _db.TaskItems
            .Where(x =>
                x.ColumnId == columnId &&
                !x.IsArchived &&
                !x.IsDeleted)
            .OrderBy(x => x.Position)
            .ToListAsync(cancellationToken);

        // =========================================================
        // 1. Đánh lại position ở SOURCE COLUMN
        // =========================================================

        for (var index = 0; index < sourceTasks.Count; index++)
        {
            sourceTasks[index].SetPosition(index);
        }

        // =========================================================
        // 2. Xác định position ở DESTINATION COLUMN
        // =========================================================

        var newPosition = Math.Min(
            position,
            destinationTasks.Count);

        // =========================================================
        // 3. Chèn task vào destination
        // =========================================================

        destinationTasks.Insert(
            newPosition,
            task);

        // =========================================================
        // 4. Đổi column + position
        //
        // Tạm thời giữ nguyên status.
        // Handler sẽ xử lý status theo ColumnType sau.
        // =========================================================

        var moveResult = task.MoveToColumn(
            columnId,
            newPosition,
            task.Status);

        if (moveResult.IsFailure)
        {
            return null;
        }

        // =========================================================
        // 5. Đánh lại position destination
        // =========================================================

        for (var index = 0; index < destinationTasks.Count; index++)
        {
            destinationTasks[index].SetPosition(index);
        }

        return task;
    }
}