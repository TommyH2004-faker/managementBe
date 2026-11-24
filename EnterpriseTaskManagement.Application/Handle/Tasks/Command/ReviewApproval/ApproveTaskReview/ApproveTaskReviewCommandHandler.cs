using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.ReviewApproval.ApproveTaskReview;

public sealed record ApproveTaskReviewCommand(Guid TaskId) : IRequest<Result>;

public sealed class ApproveTaskReviewCommandHandler : IRequestHandler<ApproveTaskReviewCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IKanbanColumnRepository _columnRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IMediator _mediator;
    private readonly IUnitOfWork _unitOfWork;

    public ApproveTaskReviewCommandHandler(
        ITaskItemRepository taskItemRepository,
        IKanbanColumnRepository columnRepository,
        IProjectRepository projectRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IMediator mediator,
        IUnitOfWork unitOfWork)
    {
        _taskItemRepository = taskItemRepository;
        _columnRepository = columnRepository;
        _projectRepository = projectRepository;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _mediator = mediator;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(ApproveTaskReviewCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure(CommonErrors.NotFound);

        if (task.Status != TaskStatusEnum.Review)
            return Result.Failure(new Error("Task.MustPassReviewBeforeDone", "Chỉ có thể phê duyệt công việc đang ở trạng thái Kiểm duyệt (Review).", ErrorType.Validation));

        var project = await _projectRepository.GetByIdAsync(task.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure(ProjectErrors.ProjectNotFound);

        var currentUserId = _currentUser.UserId;
        bool isManager = currentUserId.HasValue && project.ManagerId == currentUserId.Value;
        bool isReporter = currentUserId.HasValue && task.ReporterId == currentUserId.Value;
        bool isAdmin = _currentUser.IsAdmin;

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.MoveTask, isAdmin || isManager);
        if (guardResult.IsFailure)
            return guardResult;

        if (!isManager && !isReporter && !isAdmin)
        {
            return Result.Failure(
                new Error("Task.ReviewApprovalRequired", "Chỉ Quản lý dự án hoặc người giao việc mới có quyền phê duyệt hoàn thành công việc từ bước Kiểm duyệt (Review).", ErrorType.Forbidden));
        }

        // Find Done column via TaskStatusMapper
        var doneTypeResult = TaskStatusMapper.ToColumnType(TaskStatusEnum.Done);
        if (doneTypeResult.IsFailure)
            return Result.Failure(doneTypeResult.Error);

        var columns = await _columnRepository.GetByBoardIdAsync(task.BoardId, cancellationToken);
        var doneCol = columns.FirstOrDefault(c => c.ColumnType == doneTypeResult.Value);
        if (doneCol is null)
            return Result.Failure(new Error("Board.DoneColumnNotFound", "Không tìm thấy cột 'Hoàn thành' trong bảng Kanban này.", Domain.Enums.ErrorType.NotFound));

        // Use MoveTaskCommand to enforce all checks (checklists, predecessors)
        var moveResult = await _mediator.Send(new MoveTaskCommand(task.Id, doneCol.Id, 0), cancellationToken);
        if (moveResult.IsFailure)
            return moveResult;

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Task,
            task.Id,
            AuditAction.ChangeStatus,
            $"Phê duyệt hoàn thành công việc '{task.Title}'.",
            cancellationToken: cancellationToken);

        await _activity.RecordAsync(
            ActivityType.TaskApproved,
            task.Id,
            $"Đã phê duyệt hoàn thành công việc '{task.Title}'",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
