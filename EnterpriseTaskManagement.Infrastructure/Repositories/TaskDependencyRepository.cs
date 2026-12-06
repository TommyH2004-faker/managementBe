using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class TaskDependencyRepository : ITaskDependencyRepository
{
    private readonly ApplicationDbContext _context;

    public TaskDependencyRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TaskDependency?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.TaskDependencies
            .FirstOrDefaultAsync(d => d.Id == id && d.IsActive, cancellationToken);
    }

    public async Task<IReadOnlyList<TaskDependency>> GetByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        return await _context.TaskDependencies
            .Where(d => (d.PredecessorTaskId == taskId || d.SuccessorTaskId == taskId) && d.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskDependency>> GetPredecessorsAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        return await _context.TaskDependencies
            .Where(d => d.SuccessorTaskId == taskId && d.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskDependency>> GetSuccessorsAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        return await _context.TaskDependencies
            .Where(d => d.PredecessorTaskId == taskId && d.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid predecessorTaskId, Guid successorTaskId, CancellationToken cancellationToken = default)
    {
        return await _context.TaskDependencies
            .AnyAsync(d => d.PredecessorTaskId == predecessorTaskId && d.SuccessorTaskId == successorTaskId && d.IsActive, cancellationToken);
    }

    public async Task<bool> HasCycleAsync(Guid predecessorTaskId, Guid successorTaskId, CancellationToken cancellationToken = default)
    {
        if (predecessorTaskId == successorTaskId)
            return true;

        // DFS to check if predecessorTaskId is reachable from successorTaskId
        var visited = new HashSet<Guid>();
        var queue = new Queue<Guid>();
        queue.Enqueue(successorTaskId);
        visited.Add(successorTaskId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var nextIds = await _context.TaskDependencies
                .Where(d => d.PredecessorTaskId == current && d.IsActive)
                .Select(d => d.SuccessorTaskId)
                .ToListAsync(cancellationToken);

            foreach (var next in nextIds)
            {
                if (next == predecessorTaskId)
                    return true;

                if (visited.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return false;
    }

    public async Task AddAsync(TaskDependency dependency, CancellationToken cancellationToken = default)
    {
        await _context.TaskDependencies.AddAsync(dependency, cancellationToken);
    }

    public Task DeleteAsync(TaskDependency dependency, CancellationToken cancellationToken = default)
    {
        _context.TaskDependencies.Remove(dependency);
        return Task.CompletedTask;
    }
}
