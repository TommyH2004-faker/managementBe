using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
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

[AuthorizePermission(PermissionConstants.Task.Update)]
public sealed record ApproveTaskReviewCommand(Guid TaskId, uint? Version = null) : IRequest<Result>;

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
    private readonly IProjectAccessService? _projectAccessService;
    private readonly ITaskColumnTransitionService? _transitionService;
    private readonly IPublisher? _publisher;

    public ApproveTaskReviewCommandHandler(
        ITaskItemRepository taskItemRepository,
        IKanbanColumnRepository columnRepository,
        IProjectRepository projectRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IMediator mediator,
        IUnitOfWork unitOfWork,
        IProjectAccessService? projectAccessService = null,
        ITaskColumnTransitionService? transitionService = null,
        IPublisher? publisher = null)
    {
        _taskItemRepository = taskItemRepository;
        _columnRepository = columnRepository;
        _projectRepository = projectRepository;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _mediator = mediator;
        _unitOfWork = unitOfWork;
        _projectAccessService = projectAccessService;
        _transitionService = transitionService;
        _publisher = publisher;
    }

    public async Task<Result> Handle(ApproveTaskReviewCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        var task = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure(CommonErrors.NotFound);

        if (task.Status != TaskStatusEnum.Review)
            return Result.Failure(new Error("Task.AlreadyReviewed", "Công việc này không còn ở trạng thái Chờ duyệt hoặc đã được xử lý trước đó.", ErrorType.Conflict));

        var project = await _projectRepository.GetByIdAsync(task.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure(ProjectErrors.ProjectNotFound);

        bool isManager = project.ManagerId == currentUserId ||
                         (_projectAccessService is not null &&
                          await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId, cancellationToken));
        bool isAdmin = _currentUser.IsAdmin;

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.MoveTask, isAdmin || isManager);
        if (guardResult.IsFailure)
            return guardResult;

        if (!isManager && !isAdmin)
        {
            return Result.Failure(
                new Error("Task.ReviewApprovalRequired", "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền phê duyệt hoàn thành công việc từ bước Kiểm duyệt (Review).", ErrorType.Forbidden));
        }

        // Find Done column via TaskStatusMapper
        var doneTypeResult = TaskStatusMapper.ToColumnType(TaskStatusEnum.Done);
        if (doneTypeResult.IsFailure)
            return Result.Failure(doneTypeResult.Error);

        var columns = await _columnRepository.GetByBoardIdAsync(task.BoardId, cancellationToken);
        var doneCol = columns.FirstOrDefault(c => c.ColumnType == doneTypeResult.Value);
        if (doneCol is null)
            return Result.Failure(new Error("Board.DoneColumnNotFound", "Không tìm thấy cột 'Hoàn thành' trong bảng Kanban này.", Domain.Enums.ErrorType.NotFound));

        // Luồng chuẩn: 1 transaction, 1 SaveChanges qua ITaskColumnTransitionService (không lồng MoveTaskCommand)
        if (_transitionService is not null)
        {
            var transitionResult = await _transitionService.ExecuteTransitionAsync(
                new TaskColumnTransitionRequest(
                    TaskId: task.Id,
                    TargetColumnId: doneCol.Id,
                    Position: 0,
                    ExpectedVersion: request.Version,
                    IsReviewDecisionTransition: true,
                    RequireReviewStatus: true,
                    RequireManagerOrAdmin: true),
                onBeforeSave: async (outcome, ct) =>
                {
                    await _audit.RecordAsync(
                        AuditModule.ProjectManagement,
                        AuditEntityType.Task,
                        outcome.Task.Id,
                        AuditAction.ChangeStatus,
                        $"Phê duyệt hoàn thành công việc '{outcome.Task.Title}'.",
                        cancellationToken: ct);

                    await _activity.RecordAsync(
                        ActivityType.TaskApproved,
                        outcome.Task.Id,
                        $"Đã phê duyệt hoàn thành công việc '{outcome.Task.Title}'",
                        "Trạng thái: Review → Done",
                        ct);
                },
                cancellationToken: cancellationToken);

            if (transitionResult.IsFailure)
                return Result.Failure(transitionResult.Error);

            var outcome = transitionResult.Value!;
            if (_publisher is not null)
            {
                await _publisher.Publish(
                    new TaskCompletedEvent(
                        outcome.Task.Id,
                        outcome.Task.ProjectId,
                        outcome.Task.BoardId,
                        outcome.Task.Title,
                        currentUserId,
                        IsApproved: true),
                    cancellationToken);
            }

            return Result.Success();
        }

        // Fallback cho unit test cũ khởi tạo handler bằng mock IMediator
        var moveResult = await _mediator.Send(
            new MoveTaskCommand(
                task.Id,
                doneCol.Id,
                0,
                SuppressAuditAndActivity: true,
                IsReviewDecisionTransition: true,
                Version: request.Version),
            cancellationToken);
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
            "Trạng thái: Review → Done",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
