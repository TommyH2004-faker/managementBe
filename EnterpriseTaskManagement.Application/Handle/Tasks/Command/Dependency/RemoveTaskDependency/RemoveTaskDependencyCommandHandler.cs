using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Dependency.RemoveTaskDependency;

public sealed record RemoveTaskDependencyCommand(Guid DependencyId) : IRequest<Result>;

public sealed class RemoveTaskDependencyCommandHandler : IRequestHandler<RemoveTaskDependencyCommand, Result>
{
    private readonly ITaskDependencyRepository _dependencyRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveTaskDependencyCommandHandler(
        ITaskDependencyRepository dependencyRepository,
        ITaskItemRepository taskItemRepository,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork)
    {
        _dependencyRepository = dependencyRepository;
        _taskItemRepository = taskItemRepository;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(RemoveTaskDependencyCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        var dependency = await _dependencyRepository.GetByIdAsync(request.DependencyId, cancellationToken);
        if (dependency is null)
            return Result.Failure(CommonErrors.NotFound);

        var successor = await _taskItemRepository.GetByIdAsync(dependency.SuccessorTaskId, cancellationToken);
        if (successor is null)
            return Result.Failure(CommonErrors.NotFound);

        var project = await _projectRepository.GetByIdAsync(successor.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure(ProjectErrors.ProjectNotFound);

        bool isAdminOrManager = _currentUser.IsAdmin ||
                                project.ManagerId == currentUserId.Value ||
                                await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId.Value, cancellationToken);
        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.ModifyTask, isAdminOrManager);
        if (guardResult.IsFailure)
            return guardResult;

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(successor.ProjectId, currentUserId.Value, cancellationToken);
        if (memberCheck.IsFailure)
            return memberCheck;

        await _dependencyRepository.DeleteAsync(dependency, cancellationToken);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Task,
            successor.Id,
            AuditAction.Delete,
            $"Gỡ bỏ quan hệ phụ thuộc công việc (Id: {dependency.Id}).",
            cancellationToken: cancellationToken);

        await _activity.RecordAsync(
            ActivityType.TaskUpdated,
            successor.Id,
            "Đã gỡ bỏ ràng buộc phụ thuộc công việc.",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
