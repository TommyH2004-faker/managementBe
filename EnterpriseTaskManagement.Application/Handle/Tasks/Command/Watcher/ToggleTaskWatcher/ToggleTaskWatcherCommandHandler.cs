using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Watcher.ToggleTaskWatcher;

public sealed record ToggleTaskWatcherCommand(Guid TaskId, Guid? TargetUserId = null) : IRequest<Result<bool>>;

public sealed class ToggleTaskWatcherCommandHandler : IRequestHandler<ToggleTaskWatcherCommand, Result<bool>>
{
    private readonly ITaskWatcherRepository _watcherRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;

    public ToggleTaskWatcherCommandHandler(
        ITaskWatcherRepository watcherRepository,
        ITaskItemRepository taskItemRepository,
        IProjectAccessService projectAccessService,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork)
    {
        _watcherRepository = watcherRepository;
        _taskItemRepository = taskItemRepository;
        _projectAccessService = projectAccessService;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<bool>> Handle(ToggleTaskWatcherCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<bool>(CommonErrors.Unauthorized);

        var task = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure<bool>(CommonErrors.NotFound);

        var canAccess = await _projectAccessService.CanAccessAsync(task.ProjectId, ProjectAction.View, cancellationToken);
        if (!canAccess)
            return Result.Failure<bool>(CommonErrors.Forbidden);

        var targetId = request.TargetUserId ?? currentUserId.Value;

        var existing = await _watcherRepository.GetAsync(request.TaskId, targetId, cancellationToken);
        bool nowWatching;

        if (existing != null)
        {
            await _watcherRepository.DeleteAsync(existing, cancellationToken);
            nowWatching = false;
        }
        else
        {
            var createResult = TaskWatcher.Create(request.TaskId, targetId, currentUserId.Value);
            if (createResult.IsFailure)
                return Result.Failure<bool>(createResult.Error);

            await _watcherRepository.AddAsync(createResult.Value, cancellationToken);
            nowWatching = true;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(nowWatching);
    }
}
