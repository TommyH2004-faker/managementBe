using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.Dependency.AddTaskDependency;

public sealed record AddTaskDependencyResult(
    Guid Id,
    IReadOnlyList<string> Warnings);

public sealed record AddTaskDependencyCommand(
    Guid PredecessorTaskId,
    Guid SuccessorTaskId,
    DependencyType DependencyType
) : IRequest<Result<AddTaskDependencyResult>>;

public sealed class AddTaskDependencyCommandHandler : IRequestHandler<AddTaskDependencyCommand, Result<AddTaskDependencyResult>>
{
    private readonly ITaskDependencyRepository _dependencyRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ITaskScheduleValidator _scheduleValidator;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;

    public AddTaskDependencyCommandHandler(
        ITaskDependencyRepository dependencyRepository,
        ITaskItemRepository taskItemRepository,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        ITaskScheduleValidator scheduleValidator,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork)
    {
        _dependencyRepository = dependencyRepository;
        _taskItemRepository = taskItemRepository;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _scheduleValidator = scheduleValidator;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<AddTaskDependencyResult>> Handle(AddTaskDependencyCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<AddTaskDependencyResult>(CommonErrors.Unauthorized);

        if (request.PredecessorTaskId == request.SuccessorTaskId)
            return Result.Failure<AddTaskDependencyResult>(new Error("Dependency.Self", "Không thể tạo quan hệ phụ thuộc lên chính công việc này.", ErrorType.Validation));

        var predecessor = await _taskItemRepository.GetByIdAsync(request.PredecessorTaskId, cancellationToken);
        var successor = await _taskItemRepository.GetByIdAsync(request.SuccessorTaskId, cancellationToken);

        if (predecessor is null || predecessor.IsDeleted || successor is null || successor.IsDeleted)
            return Result.Failure<AddTaskDependencyResult>(CommonErrors.NotFound);

        if (predecessor.ProjectId != successor.ProjectId)
            return Result.Failure<AddTaskDependencyResult>(new Error("Dependency.DifferentProjects", "Hai công việc phụ thuộc phải cùng thuộc một dự án.", ErrorType.Validation));

        var project = await _projectRepository.GetByIdAsync(predecessor.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure<AddTaskDependencyResult>(ProjectErrors.ProjectNotFound);

        bool isAdminOrManager = _currentUser.IsAdmin ||
                                project.ManagerId == currentUserId.Value ||
                                await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId.Value, cancellationToken);
        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.ModifyTask, isAdminOrManager);
        if (guardResult.IsFailure)
            return Result.Failure<AddTaskDependencyResult>(guardResult.Error);

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(predecessor.ProjectId, currentUserId.Value, cancellationToken);
        if (memberCheck.IsFailure)
            return Result.Failure<AddTaskDependencyResult>(memberCheck.Error);

        if (successor.Status == TaskStatusEnum.Done &&
            predecessor.Status != TaskStatusEnum.Done)
        {
            return Result.Failure<AddTaskDependencyResult>(new Error(
                "Dependency.PredecessorIncompleteForDoneSuccessor",
                "Không thể thêm công việc tiền nhiệm chưa hoàn thành cho công việc kế nhiệm đã hoàn thành.",
                ErrorType.Validation));
        }

        var exists = await _dependencyRepository.ExistsAsync(request.PredecessorTaskId, request.SuccessorTaskId, cancellationToken);
        if (exists)
            return Result.Failure<AddTaskDependencyResult>(new Error("Dependency.AlreadyExists", "Mối quan hệ phụ thuộc giữa hai công việc này đã tồn tại.", ErrorType.Validation));

        var hasCycle = await _dependencyRepository.HasCycleAsync(request.PredecessorTaskId, request.SuccessorTaskId, cancellationToken);
        if (hasCycle)
            return Result.Failure<AddTaskDependencyResult>(new Error("Dependency.Circular", "Không thể tạo quan hệ phụ thuộc vì sẽ gây ra vòng lặp vô tận (Circular Dependency).", ErrorType.Validation));

        // Kiểm tra lệch ngày Finish-to-Start: CHỈ CẢNH BÁO (không chặn)
        var warnings = new List<string>();
        var dateWarning = _scheduleValidator.CheckDependencyDateWarning(predecessor, successor);
        if (!string.IsNullOrWhiteSpace(dateWarning))
            warnings.Add(dateWarning);

        var depResult = TaskDependency.Create(
            request.PredecessorTaskId,
            request.SuccessorTaskId,
            request.DependencyType,
            currentUserId.Value);

        if (depResult.IsFailure)
            return Result.Failure<AddTaskDependencyResult>(depResult.Error);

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

        return Result.Success(new AddTaskDependencyResult(dependency.Id, warnings));
    }
}
