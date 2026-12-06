using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Watcher.GetTaskWatchers;

public sealed record TaskWatcherDto(
    Guid UserId,
    string FullName,
    string? AvatarUrl,
    DateTime AddedAt
);

public sealed record TaskWatchersSummaryDto(
    Guid TaskId,
    bool IsWatching,
    IReadOnlyList<TaskWatcherDto> Watchers
);

public sealed record GetTaskWatchersQuery(Guid TaskId) : IRequest<Result<TaskWatchersSummaryDto>>;

public sealed class GetTaskWatchersQueryHandler : IRequestHandler<GetTaskWatchersQuery, Result<TaskWatchersSummaryDto>>
{
    private readonly ITaskWatcherRepository _watcherRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IUserRepository _userRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ICurrentUser _currentUser;

    public GetTaskWatchersQueryHandler(
        ITaskWatcherRepository watcherRepository,
        ITaskItemRepository taskItemRepository,
        IUserRepository userRepository,
        IProjectAccessService projectAccessService,
        ICurrentUser currentUser)
    {
        _watcherRepository = watcherRepository;
        _taskItemRepository = taskItemRepository;
        _userRepository = userRepository;
        _projectAccessService = projectAccessService;
        _currentUser = currentUser;
    }

    public async Task<Result<TaskWatchersSummaryDto>> Handle(GetTaskWatchersQuery request, CancellationToken cancellationToken)
    {
        var task = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure<TaskWatchersSummaryDto>(CommonErrors.NotFound);

        var canAccess = await _projectAccessService.CanAccessAsync(task.ProjectId, ProjectAction.View, cancellationToken);
        if (!canAccess)
            return Result.Failure<TaskWatchersSummaryDto>(CommonErrors.Forbidden);

        var watchers = await _watcherRepository.GetByTaskIdAsync(request.TaskId, cancellationToken);
        var userIds = watchers.Select(w => w.EmployeeId).Distinct().ToList();
        var users = await _userRepository.GetByIdsAsync(userIds, cancellationToken);
        var userDict = users.ToDictionary(u => u.Id, u => u);

        var currentUserId = _currentUser.UserId;
        bool isWatching = currentUserId.HasValue && watchers.Any(w => w.EmployeeId == currentUserId.Value);

        var dtos = watchers.Select(w =>
        {
            var user = userDict.GetValueOrDefault(w.EmployeeId);
            return new TaskWatcherDto(
                w.EmployeeId,
                user?.FullName ?? user?.Username.Value ?? "Thành viên",
                user?.AvatarUrl,
                w.AddedAt
            );
        }).ToList();

        return Result.Success(new TaskWatchersSummaryDto(
            task.Id,
            isWatching,
            dtos
        ));
    }
}
