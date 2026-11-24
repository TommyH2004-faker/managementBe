using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Dependency.AddTaskDependency;

public sealed record AddTaskDependencyCommand(
    Guid PredecessorTaskId,
    Guid SuccessorTaskId,
    DependencyType DependencyType
) : IRequest<Result<Guid>>;

public sealed class AddTaskDependencyCommandHandler : IRequestHandler<AddTaskDependencyCommand, Result<Guid>>
{
    private readonly ITaskDependencyRepository _dependencyRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;

    public AddTaskDependencyCommandHandler(
        ITaskDependencyRepository dependencyRepository,
        ITaskItemRepository taskItemRepository,
        IProjectAccessService projectAccessService,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork)
    {
        _dependencyRepository = dependencyRepository;
        _taskItemRepository = taskItemRepository;
        _projectAccessService = projectAccessService;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(AddTaskDependencyCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<Guid>(CommonErrors.Unauthorized);

        if (request.PredecessorTaskId == request.SuccessorTaskId)
            return Result.Failure<Guid>(new Error("Dependency.Self", "Không thể tạo quan hệ phụ thuộc lên chính công việc này.", ErrorType.Validation));

        var predecessor = await _taskItemRepository.GetByIdAsync(request.PredecessorTaskId, cancellationToken);
        var successor = await _taskItemRepository.GetByIdAsync(request.SuccessorTaskId, cancellationToken);

        if (predecessor is null || predecessor.IsDeleted || successor is null || successor.IsDeleted)
            return Result.Failure<Guid>(CommonErrors.NotFound);

        if (predecessor.ProjectId != successor.ProjectId)
            return Result.Failure<Guid>(new Error("Dependency.DifferentProjects", "Hai công việc phụ thuộc phải cùng thuộc một dự án.", ErrorType.Validation));

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(predecessor.ProjectId, currentUserId.Value, cancellationToken);
        if (memberCheck.IsFailure)
            return Result.Failure<Guid>(memberCheck.Error);

        var exists = await _dependencyRepository.ExistsAsync(request.PredecessorTaskId, request.SuccessorTaskId, cancellationToken);
        if (exists)
            return Result.Failure<Guid>(new Error("Dependency.AlreadyExists", "Mối quan hệ phụ thuộc giữa hai công việc này đã tồn tại.", ErrorType.Validation));

        var hasCycle = await _dependencyRepository.HasCycleAsync(request.PredecessorTaskId, request.SuccessorTaskId, cancellationToken);
        if (hasCycle)
            return Result.Failure<Guid>(new Error("Dependency.Circular", "Không thể tạo quan hệ phụ thuộc vì sẽ gây ra vòng lặp vô tận (Circular Dependency).", ErrorType.Validation));

        var depResult = TaskDependency.Create(
            request.PredecessorTaskId,
            request.SuccessorTaskId,
            request.DependencyType,
            currentUserId.Value);

        if (depResult.IsFailure)
            return Result.Failure<Guid>(depResult.Error);

        var dependency = depResult.Value;
        await _dependencyRepository.AddAsync(dependency, cancellationToken);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Task,
            successor.Id,
            AuditAction.Create,
            $"Thiết lập phụ thuộc: '{successor.Title}' phụ thuộc vào '{predecessor.Title}'.",
            cancellationToken: cancellationToken);

        await _activity.RecordAsync(
            ActivityType.TaskUpdated,
            successor.Id,
            $"Đã thêm ràng buộc phụ thuộc vào công việc: '{predecessor.Title}'",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(dependency.Id);
    }
}
