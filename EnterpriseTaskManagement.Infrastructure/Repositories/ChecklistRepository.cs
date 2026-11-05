// using EnterpriseTaskManagement.Application.Repositories;
// using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
// using EnterpriseTaskManagement.Infrastructure.Persistence;
// using Microsoft.EntityFrameworkCore;

// namespace EnterpriseTaskManagement.Infrastructure.Repositories;

// public sealed class ChecklistRepository : IChecklistRepository
// {
//     private readonly ApplicationDbContext _context;

//     public ChecklistRepository(ApplicationDbContext context)
//     {
//         _context = context;
//     }

//     public async Task<Checklist?> GetByIdAsync(
//         Guid id,
//         CancellationToken cancellationToken = default)
//     {
//         return await _context.Checklists
//             .FirstOrDefaultAsync(
//                 x => x.Id == id && !x.IsDeleted,
//                 cancellationToken);
//     }

//     public async Task<IReadOnlyList<Checklist>> GetByTaskIdAsync(
//         Guid taskId,
//         CancellationToken cancellationToken = default)
//     {
//         return await _context.Checklists
//             .Where(x =>
//                 x.TaskId == taskId &&
//                 !x.IsDeleted)
//             .Include(x => x.Items
//                 .Where(i => !i.IsDeleted))
//             .OrderBy(x => x.Id)
//             .ToListAsync(cancellationToken);
//     }

//     public async Task AddAsync(
//         Checklist checklist,
//         CancellationToken cancellationToken = default)
//     {
//         await _context.Checklists.AddAsync(
//             checklist,
//             cancellationToken);
//     }
// }

using System.Linq;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class ChecklistRepository : IChecklistRepository
{
    private readonly ApplicationDbContext _context;

    public ChecklistRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Checklist?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Checklists
            .FirstOrDefaultAsync(
                x => x.Id == id && !x.IsDeleted,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Checklist>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Checklists
            .Where(x =>
                x.TaskId == taskId &&
                !x.IsDeleted)
            .Include(x => x.Items
                .Where(i => !i.IsDeleted))
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Checklist checklist,
        CancellationToken cancellationToken = default)
    {
        await _context.Checklists.AddAsync(
            checklist,
            cancellationToken);
    }

    public async Task RecalculateTaskProgressAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        if (taskId == Guid.Empty)
            return;

        var visited = new HashSet<Guid>();

        await RecalculateTaskAndParentsAsync(
            taskId,
            visited,
            cancellationToken);
    }

    private async Task RecalculateTaskAndParentsAsync(
        Guid taskId,
        HashSet<Guid> visited,
        CancellationToken cancellationToken)
    {
        // Tránh lặp vô hạn nếu ParentTaskId vô tình tạo thành chu trình.
        if (!visited.Add(taskId))
            return;

        var task = await _context.TaskItems
            .FirstOrDefaultAsync(
                t => t.Id == taskId && !t.IsDeleted,
                cancellationToken);

        if (task is null)
            return;

        // Phương án A:
        // Nếu có Child Task đang hoạt động, Parent lấy Progress từ các Child.
        // Checklist riêng của Parent không được tính trong trường hợp này.
        var children = await _context.TaskItems
            .Where(child =>
                child.ParentTaskId == task.Id &&
                !child.IsDeleted &&
                !child.IsArchived)
            .Select(child => new
            {
                child.Id,
                child.Progress,
                child.StoryPoint
            })
            .ToListAsync(cancellationToken);

        int progress;

        if (children.Count > 0)
        {
            var weightedChildren = children
                .Where(child => child.StoryPoint > 0)
                .ToList();

            if (weightedChildren.Count > 0)
            {
                var totalStoryPoint = weightedChildren
                    .Sum(child => child.StoryPoint);

                var weightedProgress = weightedChildren
                    .Sum(child => child.Progress * child.StoryPoint);

                progress = (int)Math.Round(
                    (double)weightedProgress / totalStoryPoint,
                    MidpointRounding.AwayFromZero);
            }
            else
            {
                progress = (int)Math.Round(
                    children.Average(child => child.Progress),
                    MidpointRounding.AwayFromZero);
            }
        }
        else
        {
            // Leaf Task: lấy tất cả ChecklistItem thuộc các Checklist
            // chưa bị xóa và bản thân Item cũng chưa bị xóa.
            var activeItems = _context.ChecklistItems
                .Where(item =>
                    !item.IsDeleted &&
                    _context.Checklists.Any(checklist =>
                        checklist.Id == item.ChecklistId &&
                        checklist.TaskId == task.Id &&
                        !checklist.IsDeleted));

            var totalItems = await activeItems
                .CountAsync(cancellationToken);

            if (totalItems == 0)
            {
                progress = 0;
            }
            else
            {
                var completedItems = await activeItems
                    .CountAsync(
                        item => item.IsCompleted,
                        cancellationToken);

                progress = (int)Math.Round(
                    (double)completedItems / totalItems * 100,
                    MidpointRounding.AwayFromZero);
            }
        }

        task.UpdateProgress(progress);

        // Nếu Task hiện tại có Parent thì cập nhật tiếp Parent
        // và các cấp tổ tiên.
        if (task.ParentTaskId.HasValue)
        {
            await RecalculateTaskAndParentsAsync(
                task.ParentTaskId.Value,
                visited,
                cancellationToken);
        }
    }
}