using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskMoveEvent;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using Microsoft.Extensions.Options;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;

public sealed class MoveTaskCommandHandler
    : IRequestHandler<MoveTaskCommand, Result>
{
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;
    private readonly ITaskColumnTransitionService _transitionService;

    public MoveTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        IChecklistRepository checklistRepository,
        ITaskDependencyRepository dependencyRepository,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        IWipLimitChecker wipLimitChecker,
        IAuditTrail audit,
        IActivityTrail activity,
        IKanbanColumnRepository columnRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher,
        IOptions<TaskRulesOptions>? taskRulesOptions = null,
        ITaskColumnTransitionService? transitionService = null,
        IColumnConcurrencyGuard? concurrencyGuard = null)
    {
        _audit = audit;
        _activity = activity;
        _currentUser = currentUser;
        _publisher = publisher;
        _transitionService = transitionService ?? new TaskColumnTransitionService(
            taskItemRepository,
            checklistRepository,
            dependencyRepository,
            projectRepository,
            projectAccessService,
            wipLimitChecker,
            columnRepository,
            unitOfWork,
            currentUser,
            concurrencyGuard,
            taskRulesOptions);
    }

    public async Task<Result> Handle(
        MoveTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        var transitionRequest = new TaskColumnTransitionRequest(
            TaskId: request.TaskId,
            TargetColumnId: request.ColumnId,
            Position: request.Position,
            ExpectedVersion: request.Version,
            IsReviewDecisionTransition: request.IsReviewDecisionTransition);

        var transitionResult = await _transitionService.ExecuteTransitionAsync(
            transitionRequest,
            onBeforeSave: async (outcome, ct) =>
            {
                var isChangingColumn = outcome.OldColumnId != request.ColumnId;
                if (!isChangingColumn || request.SuppressAuditAndActivity)
                    return;

                await _audit.RecordAsync(
                    AuditModule.ProjectManagement, AuditEntityType.Task, outcome.Task.Id, AuditAction.ChangeStatus,
                    $"Chuyển task '{outcome.Task.Title}' sang cột '{outcome.TargetColumnName}'.",
                    new { ColumnId = outcome.OldColumnId, Status = outcome.OldStatus },
                    new { request.ColumnId, outcome.Task.Status, SelfApprovedByAdminOrPm = outcome.IsSelfApprovalByAdminOrPm },
                    cancellationToken: ct);

                var isWithdrawingFromReview =
                    outcome.OldStatus == TaskStatusEnum.Review &&
                    outcome.Task.Status is TaskStatusEnum.InProgress or TaskStatusEnum.Todo;

                var currentEmployeeId = _currentUser.EmployeeId;
                var actorIsActiveAssignee = outcome.Task.Assignees.Any(a =>
                    a.IsActive &&
                    (a.EmployeeId == currentUserId ||
                     (currentEmployeeId.HasValue && a.EmployeeId == currentEmployeeId.Value)));

                // Người khác (không phải assignee) rút task khỏi Chờ duyệt -> dùng ActivityType.TaskReviewWithdrawn để tính là 1 vòng duyệt mới.
                // Assignee tự rút -> giữ ActivityType.TaskMoved để không phá cơ chế chống spam khi tự kéo ra kéo vào.
                var activityType = isWithdrawingFromReview && !actorIsActiveAssignee
                    ? ActivityType.TaskReviewWithdrawn
                    : ActivityType.TaskMoved;

                var activityTitle = outcome.IsSelfApprovalByAdminOrPm
                    ? $"Tự duyệt hoàn thành công việc (Admin/PM) sang cột '{outcome.TargetColumnName}'"
                    : outcome.OldStatus == TaskStatusEnum.Done && outcome.Task.Status == TaskStatusEnum.InProgress
                        ? $"Đã mở lại công việc (Reopen) về cột '{outcome.TargetColumnName}'"
                        : outcome.Task.Status == TaskStatusEnum.Review && outcome.OldStatus != TaskStatusEnum.Review
                            ? $"Đã gửi công việc sang Kiểm duyệt ({outcome.TargetColumnName})"
                            : isWithdrawingFromReview
                                ? $"Đã rút công việc khỏi Chờ duyệt về cột '{outcome.TargetColumnName}'"
                                : $"Chuyển task sang cột '{outcome.TargetColumnName}'";

                var activityDescription = outcome.NewStatus == TaskStatusEnum.Done && outcome.IncompleteChecklistItemCount > 0
                    ? $"Trạng thái: {outcome.OldStatus} → {outcome.Task.Status} (còn {outcome.IncompleteChecklistItemCount} mục checklist chưa hoàn thành)"
                    : $"Trạng thái: {outcome.OldStatus} → {outcome.Task.Status}";

                await _activity.RecordAsync(
                    activityType, outcome.Task.Id, activityTitle,
                    activityDescription,
                    ct);
            },
            cancellationToken: cancellationToken);

        if (transitionResult.IsFailure)
            return Result.Failure(transitionResult.Error);

        var outcome = transitionResult.Value!;
        var isChangingColumnAfterCommit = outcome.OldColumnId != request.ColumnId;

        // Phát sự kiện thông báo SAU KHI transaction đã commit (KHÔNG gửi Notification cho Todo <-> InProgress)
        if (isChangingColumnAfterCommit && !request.SuppressMovedNotification)
        {
            if (outcome.Task.Status == TaskStatusEnum.Review && outcome.OldStatus != TaskStatusEnum.Review)
            {
                var reviewCycleId = _activity.LastRecordedActivityId ?? Guid.NewGuid();
                await _publisher.Publish(
                    new TaskSubmittedForReviewEvent(
                        outcome.Task.Id,
                        outcome.Task.ProjectId,
                        outcome.Task.BoardId,
                        outcome.Task.Title,
                        currentUserId,
                        reviewCycleId),
                    cancellationToken);
            }
            else if (outcome.Task.Status == TaskStatusEnum.Done && outcome.OldStatus == TaskStatusEnum.Review)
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
            else if (outcome.OldStatus == TaskStatusEnum.Review &&
                     outcome.Task.Status is TaskStatusEnum.InProgress or TaskStatusEnum.Todo)
            {
                await _publisher.Publish(
                    new TaskWithdrawnFromReviewEvent(
                        outcome.Task.Id,
                        outcome.Task.ProjectId,
                        outcome.Task.BoardId,
                        outcome.Task.Title,
                        outcome.TargetColumnName,
                        currentUserId),
                    cancellationToken);
            }
            else if (outcome.OldStatus == TaskStatusEnum.Done && outcome.Task.Status == TaskStatusEnum.InProgress)
            {
                await _publisher.Publish(
                    new TaskReopenedEvent(
                        outcome.Task.Id,
                        outcome.Task.ProjectId,
                        outcome.Task.BoardId,
                        outcome.Task.Title,
                        currentUserId),
                    cancellationToken);
            }
        }

        return Result.Success();
    }
}
