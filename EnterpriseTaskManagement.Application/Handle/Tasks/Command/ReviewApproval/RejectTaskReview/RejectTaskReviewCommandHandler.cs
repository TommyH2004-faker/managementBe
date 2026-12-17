using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.ReviewApproval.RejectTaskReview;

[AuthorizePermission(PermissionConstants.Task.Update)]
public sealed record RejectTaskReviewCommand(Guid TaskId, string Reason, uint? Version = null) : IRequest<Result>;

public sealed class RejectTaskReviewCommandHandler : IRequestHandler<RejectTaskReviewCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IKanbanColumnRepository _columnRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IMediator _mediator;
    private readonly ITaskNotificationRecipientResolver _taskRecipientResolver;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProjectAccessService? _projectAccessService;
    private readonly ITaskColumnTransitionService? _transitionService;

    public RejectTaskReviewCommandHandler(
        ITaskItemRepository taskItemRepository,
        IKanbanColumnRepository columnRepository,
        IProjectRepository projectRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IMediator mediator,
        ITaskNotificationRecipientResolver taskRecipientResolver,
        INotificationService notificationService,
        IUnitOfWork unitOfWork,
        IProjectAccessService? projectAccessService = null,
        ITaskColumnTransitionService? transitionService = null)
    {
        _taskItemRepository = taskItemRepository;
        _columnRepository = columnRepository;
        _projectRepository = projectRepository;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _mediator = mediator;
        _taskRecipientResolver = taskRecipientResolver;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
        _projectAccessService = projectAccessService;
        _transitionService = transitionService;
    }

    public async Task<Result> Handle(RejectTaskReviewCommand request, CancellationToken cancellationToken)
    {
        var trimmedReason = request.Reason?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedReason))
            return Result.Failure(new Error("Task.RejectReasonRequired", "Vui lòng nhập lý do yêu cầu chỉnh sửa lại công việc.", ErrorType.Validation));

        if (trimmedReason.Length < 5)
            return Result.Failure(new Error("Task.RejectReasonTooShort", "Lý do yêu cầu chỉnh sửa phải có ít nhất 5 ký tự.", ErrorType.Validation));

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
                new Error("Task.ReviewApprovalRequired", "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền yêu cầu chỉnh sửa lại công việc từ bước Kiểm duyệt.", ErrorType.Forbidden));
        }

        // Tìm cột InProgress thông qua TaskStatusMapper
        var inProgressTypeResult = TaskStatusMapper.ToColumnType(TaskStatusEnum.InProgress);
        if (inProgressTypeResult.IsFailure)
            return Result.Failure(inProgressTypeResult.Error);

        var columns = await _columnRepository.GetByBoardIdAsync(task.BoardId, cancellationToken);
        var inProgressCol = columns.FirstOrDefault(c => c.ColumnType == inProgressTypeResult.Value);
        if (inProgressCol is null)
            return Result.Failure(new Error("Board.ColumnNotFound", "Không tìm thấy cột 'Đang thực hiện' (InProgress) trong bảng Kanban này.", ErrorType.NotFound));

        // Luồng chuẩn: 1 transaction, 1 SaveChanges qua ITaskColumnTransitionService (không lồng MoveTaskCommand)
        if (_transitionService is not null)
        {
            var transitionResult = await _transitionService.ExecuteTransitionAsync(
                new TaskColumnTransitionRequest(
                    TaskId: task.Id,
                    TargetColumnId: inProgressCol.Id,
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
                        $"Yêu cầu sửa lại công việc '{outcome.Task.Title}'. Lý do: {trimmedReason}",
                        cancellationToken: ct);

                    await _activity.RecordAsync(
                        ActivityType.TaskRejected,
                        outcome.Task.Id,
                        $"Yêu cầu chỉnh sửa công việc '{outcome.Task.Title}'",
                        $"Trạng thái: Review → InProgress. Lý do: {trimmedReason}",
                        ct);
                },
                cancellationToken: cancellationToken);

            if (transitionResult.IsFailure)
                return Result.Failure(transitionResult.Error);
        }
        else
        {
            // Fallback cho unit test cũ khởi tạo handler bằng mock IMediator
            var moveResult = await _mediator.Send(
                new MoveTaskCommand(
                    task.Id,
                    inProgressCol.Id,
                    0,
                    SuppressMovedNotification: true,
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
                $"Yêu cầu sửa lại công việc '{task.Title}'. Lý do: {trimmedReason}",
                cancellationToken: cancellationToken);

            await _activity.RecordAsync(
                ActivityType.TaskRejected,
                task.Id,
                $"Yêu cầu chỉnh sửa công việc '{task.Title}'",
                $"Trạng thái: Review → InProgress. Lý do: {trimmedReason}",
                cancellationToken: cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        // Gửi thông báo lý do yêu cầu chỉnh sửa tới các Assignees đang active của Task (trừ actor)
        try
        {
            var recipientUserIds = await _taskRecipientResolver.ResolveActiveAssigneesAsync(
                task.Id,
                currentUserId,
                cancellationToken);

            if (recipientUserIds.Count > 0)
            {
                await _notificationService.SendToUsersAsync(
                    title: "Yêu cầu chỉnh sửa công việc",
                    content: $"Công việc '{task.Title}' cần chỉnh sửa lại: {trimmedReason}",
                    type: NotificationType.Task,
                    priority: NotificationPriority.High,
                    senderUserId: currentUserId,
                    recipientUserIds: recipientUserIds,
                    taskId: task.Id,
                    projectId: task.ProjectId,
                    boardId: task.BoardId,
                    notificationCode: "TASK_REJECTED",
                    cancellationToken: cancellationToken);
            }
        }
        catch
        {
            // Logging can be ignored or suppressed so main transaction succeeds
        }

        return Result.Success();
    }
}
