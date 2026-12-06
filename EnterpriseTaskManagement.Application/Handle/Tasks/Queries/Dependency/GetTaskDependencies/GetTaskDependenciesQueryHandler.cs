using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Dependency.GetTaskDependencies;

public sealed record DependencyTaskDto(
    Guid DependencyId,
    Guid TaskId,
    string Title,
    Domain.Enums.TaskManagementEnum.TaskStatus Status,
    bool IsOverdue,
    DateTime? DueDate,
    DependencyType DependencyType
);

public sealed record TaskDependenciesSummaryDto(
    Guid TaskId,
    bool HasUnfinishedPredecessors,
    IReadOnlyList<DependencyTaskDto> Predecessors,
    IReadOnlyList<DependencyTaskDto> Successors
);

public sealed record GetTaskDependenciesQuery(Guid TaskId) : IRequest<Result<TaskDependenciesSummaryDto>>;

public sealed class GetTaskDependenciesQueryHandler : IRequestHandler<GetTaskDependenciesQuery, Result<TaskDependenciesSummaryDto>>
{
    private readonly ITaskDependencyRepository _dependencyRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectAccessService _projectAccessService;

    public GetTaskDependenciesQueryHandler(
        ITaskDependencyRepository dependencyRepository,
        ITaskItemRepository taskItemRepository,
        IProjectAccessService projectAccessService)
    {
        _dependencyRepository = dependencyRepository;
        _taskItemRepository = taskItemRepository;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result<TaskDependenciesSummaryDto>> Handle(GetTaskDependenciesQuery request, CancellationToken cancellationToken)
    {
        var task = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure<TaskDependenciesSummaryDto>(CommonErrors.NotFound);

        var canAccess = await _projectAccessService.CanAccessAsync(task.ProjectId, ProjectAction.View, cancellationToken);
        if (!canAccess)
            return Result.Failure<TaskDependenciesSummaryDto>(CommonErrors.Forbidden);

        var predDeps = await _dependencyRepository.GetPredecessorsAsync(request.TaskId, cancellationToken);
        var succDeps = await _dependencyRepository.GetSuccessorsAsync(request.TaskId, cancellationToken);

        var allRelatedTaskIds = predDeps.Select(d => d.PredecessorTaskId)
            .Concat(succDeps.Select(d => d.SuccessorTaskId))
            .Distinct()
            .ToList();

        var relatedTasks = new Dictionary<Guid, Domain.Entities.TaskManagement.TaskItem>();
        foreach (var id in allRelatedTaskIds)
        {
            var t = await _taskItemRepository.GetByIdAsync(id, cancellationToken);
            if (t != null && !t.IsDeleted)
                relatedTasks[id] = t;
        }

        var predecessors = predDeps
            .Where(d => relatedTasks.ContainsKey(d.PredecessorTaskId))
            .Select(d =>
            {
                var t = relatedTasks[d.PredecessorTaskId];
                return new DependencyTaskDto(
                    d.Id,
                    t.Id,
                    t.Title,
                    t.Status,
                    t.IsOverdue,
                    t.DueDate,
                    d.DependencyType
                );
            }).ToList();

        var successors = succDeps
            .Where(d => relatedTasks.ContainsKey(d.SuccessorTaskId))
            .Select(d =>
            {
                var t = relatedTasks[d.SuccessorTaskId];
                return new DependencyTaskDto(
                    d.Id,
                    t.Id,
                    t.Title,
                    t.Status,
                    t.IsOverdue,
                    t.DueDate,
                    d.DependencyType
                );
            }).ToList();

        bool hasUnfinished = predecessors.Any(p => p.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done);

        return Result.Success(new TaskDependenciesSummaryDto(
            task.Id,
            hasUnfinished,
            predecessors,
            successors
        ));
    }
}
