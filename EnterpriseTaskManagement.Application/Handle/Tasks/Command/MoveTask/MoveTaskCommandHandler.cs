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
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IChecklistRepository _checklistRepository;
    private readonly ITaskDependencyRepository _dependencyRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly IWipLimitChecker _wipLimitChecker;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IKanbanColumnRepository _columnRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;
    private readonly TaskRulesOptions _taskRules;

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
        IOptions<TaskRulesOptions>? taskRulesOptions = null)
    {
        _taskItemRepository = taskItemRepository;
        _checklistRepository = checklistRepository;
        _dependencyRepository = dependencyRepository;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _wipLimitChecker = wipLimitChecker;
        _audit = audit;
        _activity = activity;
        _columnRepository = columnRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _publisher = publisher;
        _taskRules = taskRulesOptions?.Value ?? new TaskRulesOptions();
    }

    public async Task<Result> Handle(
        MoveTaskCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate đầu vào + tồn tại Task và Column
        if (request.TaskId == Guid.Empty ||
            request.ColumnId == Guid.Empty ||
            request.Position < 0)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Unauthorized);
        }

        var before = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (before is null || before.IsDeleted)
            return Result.Failure(CommonErrors.NotFound);

        var column = await _columnRepository.GetByIdAsync(request.ColumnId, cancellationToken);
        if (column is null)
            return Result.Failure(CommonErrors.NotFound);

        // 2. Cột đích phải cùng Board với Task
        if (column.BoardId != before.BoardId)
        {
            return Result.Failure(new Error(
                "Task.ColumnDifferentBoard",
                "Cột đích không thuộc cùng bảng Kanban với công việc này.",
                ErrorType.Validation));
        }

        // 3. ProjectGuard: kiểm tra trạng thái dự án (Planning/Active cho phép; OnHold/Completed/Cancelled chặn)
        var project = await _projectRepository.GetByIdAsync(before.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure(ProjectErrors.ProjectNotFound);

        bool isManager = await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId, cancellationToken);
        bool isAdmin = _currentUser.IsAdmin;

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.MoveTask, isAdmin || isManager);
        if (guardResult.IsFailure)
            return guardResult;

        // 4. Người gọi phải là thành viên, PM hoặc Admin của dự án
        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(before.ProjectId, currentUserId, cancellationToken);
        if (memberCheck.IsFailure)
            return memberCheck;

        // 5. Ánh xạ ColumnType -> TaskStatus qua hàm duy nhất TaskStatusMapper (từ chối Custom / không hợp lệ)
        var statusResult = TaskStatusMapper.FromColumnType(column.ColumnType);
        if (statusResult.IsFailure)
            return Result.Failure(statusResult.Error);

        var newStatus = statusResult.Value;
        var oldColumnId = before.ColumnId;
        var oldStatus = before.Status;
        var isChangingColumn = oldColumnId != request.ColumnId;

        // 5.1. Khi dự án còn ở giai đoạn Lên kế hoạch (Planning), chỉ cho phép sắp xếp trong nội bộ cột Todo
        if (project.Status == Domain.Enums.ProjectManagementEnum.ProjectStatus.Planning &&
            (isChangingColumn || newStatus != TaskStatusEnum.Todo))
        {
            return Result.Failure(new Error(
                "Project.PlanningExecutionLocked",
                "Dự án đang ở giai đoạn Lên kế hoạch. Chỉ cho phép sắp xếp công việc trong cột Cần làm; Quản lý dự án cần kích hoạt dự án sang Đang hoạt động trước khi thực hiện công việc.",
                ErrorType.Validation));
        }

        // 5.2. Không cho phép nhảy cóc từ Todo thẳng sang Review (phải qua InProgress)
        if (oldStatus == TaskStatusEnum.Todo && newStatus == TaskStatusEnum.Review)
        {
            return Result.Failure(new Error(
                "Task.CannotSkipInProgress",
                "Công việc cần được chuyển sang cột Đang thực hiện trước khi gửi sang Chờ duyệt.",
                ErrorType.Validation));
        }

        // 6. Kiểm tra giới hạn WIP của cột đích (không tính chính task đang kéo)
        if (isChangingColumn)
        {
            var wipResult = await _wipLimitChecker.EnsureCanAddAsync(
                column,
                additionalCount: 1,
                excludeTaskId: before.Id,
                cancellationToken: cancellationToken);
            if (wipResult.IsFailure)
                return wipResult;
        }

        // 7. Luật phụ thuộc Finish-to-Start (b):
        // Chặn kéo sang Done luôn bật; chặn kéo sang InProgress/Review theo cấu hình TaskRules:BlockStartWhenPredecessorUnfinished (mặc định true)
        bool mustCheckPredecessors =
            newStatus == TaskStatusEnum.Done ||
            (_taskRules.BlockStartWhenPredecessorUnfinished &&
             newStatus is TaskStatusEnum.InProgress or TaskStatusEnum.Review &&
             oldStatus != newStatus);

        if (mustCheckPredecessors)
        {
            var predecessors = await _dependencyRepository.GetPredecessorsAsync(request.TaskId, cancellationToken);
            foreach (var pred in predecessors)
            {
                var predTask = await _taskItemRepository.GetByIdAsync(pred.PredecessorTaskId, cancellationToken);
                if (predTask is not null && !predTask.IsDeleted && predTask.Status != TaskStatusEnum.Done)
                {
                    return Result.Failure(new Error(
                        "Task.PredecessorIncomplete",
                        $"Không thể chuyển công việc sang '{column.Name}' vì công việc tiền nhiệm '{predTask.Title}' chưa hoàn thành. Vui lòng hoàn thành công việc tiền nhiệm trước.",
                        ErrorType.Validation));
                }
            }
        }

        // 8. Luật Subtask + Cổng Done (không bắt buộc 100% Checklist hoàn thành)
        bool isSelfApprovalByAdminOrPm = false;
        int incompleteChecklistItemCount = 0;
        if (newStatus == TaskStatusEnum.Done && oldStatus != TaskStatusEnum.Done)
        {
            // 8a. Không cho cha sang Done khi còn subtask chưa Done
            var subtasks = await _taskItemRepository.GetSubtasksAsync(request.TaskId, cancellationToken);
            var incompleteSubtask = subtasks.FirstOrDefault(s => !s.IsDeleted && s.Status != TaskStatusEnum.Done);
            if (incompleteSubtask is not null)
            {
                return Result.Failure(new Error(
                    "Task.SubtasksIncomplete",
                    $"Không thể hoàn thành công việc vì còn công việc con '{incompleteSubtask.Title}' chưa hoàn thành.",
                    ErrorType.Validation));
            }

            // 8b. Ghi nhận số mục Checklist chưa hoàn thành (nếu có) để lưu vào ActivityLog.
            // Không chặn Review -> Done, không tự động tick CheckItem hay hoàn thành Checklist, không phát TASK_CHECKLIST_COMPLETED.
            var checklists = await _checklistRepository.GetByTaskIdAsync(request.TaskId, cancellationToken);
            if (checklists is not null)
            {
                incompleteChecklistItemCount = checklists
                    .Where(c => !c.IsDeleted)
                    .Sum(c => c.Items.Count(i => !i.IsDeleted && !i.IsCompleted));
            }

            // 8c. Cổng Done: BẮT BUỘC đi từ Review -> Done (mọi vai trò kể cả Admin)
            if (oldStatus != TaskStatusEnum.Review)
            {
                return Result.Failure(new Error(
                    "Task.MustPassReviewBeforeDone",
                    "Công việc phải đi qua bước Kiểm duyệt (Review) trước khi chuyển sang Hoàn thành (Done). Không cho phép kéo trực tiếp từ cột khác sang Done.",
                    ErrorType.Validation));
            }

            // 8d. Chỉ Admin hoặc PM của dự án mới có quyền phê duyệt hoàn thành (không cấp quyền theo Reporter)
            if (!isManager && !isAdmin)
            {
                return Result.Failure(new Error(
                    "Task.ReviewApprovalRequired",
                    "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền phê duyệt hoàn thành công việc từ bước Kiểm duyệt (Review).",
                    ErrorType.Forbidden));
            }

            // 8e. Ghi nhận nếu Admin/PM tự duyệt công việc có tên mình trong Assignees
            bool isActiveAssignee = before.Assignees.Any(a => a.IsActive && a.EmployeeId == currentUserId);
            if (isActiveAssignee)
            {
                isSelfApprovalByAdminOrPm = true;
            }
        }

        // 8.5. Khóa rời khỏi Review (Employee không được tự rút khỏi Review; PM/Admin phải dùng chức năng Reject về InProgress)
        if (oldStatus == TaskStatusEnum.Review &&
            newStatus != TaskStatusEnum.Review &&
            newStatus != TaskStatusEnum.Done)
        {
            if (!isAdmin && !isManager)
            {
                return Result.Failure(new Error(
                    "Task.ReviewWithdrawForbidden",
                    "Công việc đang chờ kiểm duyệt (Review). Nhân viên không được tự ý rút công việc ra khỏi bước Kiểm duyệt.",
                    ErrorType.Forbidden));
            }

            if (newStatus != TaskStatusEnum.InProgress || !request.IsReviewDecisionTransition)
            {
                return Result.Failure(new Error(
                    "Task.ReviewMustUseReject",
                    "Vui lòng sử dụng chức năng Từ chối kiểm duyệt (Reject) kèm lý do để trả công việc về Đang thực hiện (InProgress).",
                    ErrorType.Validation));
            }
        }

        // 9. Rời khỏi Done (mở lại công việc đã hoàn thành): Chỉ Admin / PM và mặc định chỉ về InProgress
        if (oldStatus == TaskStatusEnum.Done && newStatus != TaskStatusEnum.Done)
        {
            if (!isAdmin && !isManager)
            {
                return Result.Failure(new Error(
                    "Task.ReopenFromDoneForbidden",
                    "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền mở lại công việc đã hoàn thành.",
                    ErrorType.Forbidden));
            }

            if (newStatus != TaskStatusEnum.InProgress)
            {
                return Result.Failure(new Error(
                    "Task.ReopenMustReturnToInProgress",
                    "Khi mở lại công việc đã hoàn thành (Reopen), công việc phải được chuyển về trạng thái Đang thực hiện (InProgress).",
                    ErrorType.Validation));
            }
        }

        // 10. Thực hiện Reorder & Lưu DB
        var task = await _taskItemRepository.ReorderAsync(
            request.ColumnId,
            request.TaskId,
            request.Position,
            newStatus,
            cancellationToken);

        if (task is null)
            return Result.Failure(CommonErrors.NotFound);

        if (isChangingColumn && !request.SuppressAuditAndActivity)
        {
            await _audit.RecordAsync(
                AuditModule.ProjectManagement, AuditEntityType.Task, task.Id, AuditAction.ChangeStatus,
                $"Chuyển task '{task.Title}' sang cột '{column.Name}'.",
                new { ColumnId = oldColumnId, Status = oldStatus },
                new { request.ColumnId, task.Status, SelfApprovedByAdminOrPm = isSelfApprovalByAdminOrPm },
                cancellationToken: cancellationToken);

            var activityTitle = isSelfApprovalByAdminOrPm
                ? $"Tự duyệt hoàn thành công việc (Admin/PM) sang cột '{column.Name}'"
                : oldStatus == TaskStatusEnum.Done && task.Status == TaskStatusEnum.InProgress
                    ? $"Đã mở lại công việc (Reopen) về cột '{column.Name}'"
                    : task.Status == TaskStatusEnum.Review && oldStatus != TaskStatusEnum.Review
                        ? $"Đã gửi công việc sang Kiểm duyệt ({column.Name})"
                        : $"Chuyển task sang cột '{column.Name}'";

            var activityDescription = newStatus == TaskStatusEnum.Done && incompleteChecklistItemCount > 0
                ? $"Trạng thái: {oldStatus} → {task.Status} (còn {incompleteChecklistItemCount} mục checklist chưa hoàn thành)"
                : $"Trạng thái: {oldStatus} → {task.Status}";

            await _activity.RecordAsync(
                ActivityType.TaskMoved, task.Id, activityTitle,
                activityDescription,
                cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // 11. Phát sự kiện thông báo theo đúng hành động nghiệp vụ (KHÔNG gửi Notification cho Todo <-> InProgress)
        if (isChangingColumn && !request.SuppressMovedNotification)
        {
            if (task.Status == TaskStatusEnum.Review && oldStatus != TaskStatusEnum.Review)
            {
                var reviewCycleId = _activity.LastRecordedActivityId ?? Guid.NewGuid();
                await _publisher.Publish(
                    new TaskSubmittedForReviewEvent(
                        task.Id,
                        task.ProjectId,
                        task.BoardId,
                        task.Title,
                        currentUserId,
                        reviewCycleId),
                    cancellationToken);
            }
            else if (task.Status == TaskStatusEnum.Done && oldStatus == TaskStatusEnum.Review)
            {
                await _publisher.Publish(
                    new TaskCompletedEvent(
                        task.Id,
                        task.ProjectId,
                        task.BoardId,
                        task.Title,
                        currentUserId,
                        IsApproved: true),
                    cancellationToken);
            }
            else if (oldStatus == TaskStatusEnum.Done && task.Status == TaskStatusEnum.InProgress)
            {
                await _publisher.Publish(
                    new TaskReopenedEvent(
                        task.Id,
                        task.ProjectId,
                        task.BoardId,
                        task.Title,
                        currentUserId),
                    cancellationToken);
            }
        }

        return Result.Success();
    }
}
