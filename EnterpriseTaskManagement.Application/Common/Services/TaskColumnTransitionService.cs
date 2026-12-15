using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Services;
using Microsoft.Extensions.Options;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Common.Services;

public sealed class TaskColumnTransitionService : ITaskColumnTransitionService
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IChecklistRepository _checklistRepository;
    private readonly ITaskDependencyRepository _dependencyRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly IWipLimitChecker _wipLimitChecker;
    private readonly IKanbanColumnRepository _columnRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IColumnConcurrencyGuard? _concurrencyGuard;
    private readonly TaskRulesOptions _taskRules;

    public TaskColumnTransitionService(
        ITaskItemRepository taskItemRepository,
        IChecklistRepository checklistRepository,
        ITaskDependencyRepository dependencyRepository,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        IWipLimitChecker wipLimitChecker,
        IKanbanColumnRepository columnRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IColumnConcurrencyGuard? concurrencyGuard = null,
        IOptions<TaskRulesOptions>? taskRulesOptions = null)
    {
        _taskItemRepository = taskItemRepository;
        _checklistRepository = checklistRepository;
        _dependencyRepository = dependencyRepository;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _wipLimitChecker = wipLimitChecker;
        _columnRepository = columnRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _concurrencyGuard = concurrencyGuard;
        _taskRules = taskRulesOptions?.Value ?? new TaskRulesOptions();
    }

    public async Task<Result<TaskColumnTransitionOutcome>> ExecuteTransitionAsync(
        TaskColumnTransitionRequest request,
        Func<TaskColumnTransitionOutcome, CancellationToken, Task>? onBeforeSave = null,
        CancellationToken cancellationToken = default)
    {
        if (request.TaskId == Guid.Empty || request.TargetColumnId == Guid.Empty || request.Position < 0)
            return Result.Failure<TaskColumnTransitionOutcome>(CommonErrors.Validation);

        if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
            return Result.Failure<TaskColumnTransitionOutcome>(CommonErrors.Unauthorized);

        // Xác định cột nguồn ban đầu để khóa các cột theo thứ tự Id tăng dần (tránh deadlock)
        var initialTask = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (initialTask is null || initialTask.IsDeleted)
            return Result.Failure<TaskColumnTransitionOutcome>(CommonErrors.NotFound);

        var expectedSourceColumnId = initialTask.ColumnId;
        var columnsToLock = new[] { expectedSourceColumnId, request.TargetColumnId };

        Task<Result<TaskColumnTransitionOutcome>> CoreWork(CancellationToken ct) =>
            ExecuteInsideLockAsync(request, currentUserId, expectedSourceColumnId, onBeforeSave, ct);

        if (_concurrencyGuard is not null)
        {
            return await _concurrencyGuard.ExecuteWithColumnLocksAsync(
                columnsToLock,
                CoreWork,
                cancellationToken);
        }

        return await CoreWork(cancellationToken);
    }

    private async Task<Result<TaskColumnTransitionOutcome>> ExecuteInsideLockAsync(
        TaskColumnTransitionRequest request,
        Guid currentUserId,
        Guid expectedSourceColumnId,
        Func<TaskColumnTransitionOutcome, CancellationToken, Task>? onBeforeSave,
        CancellationToken cancellationToken)
    {
        // Đọc lại task SAU KHI đã khóa cột
        var before = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (before is null || before.IsDeleted)
            return Result.Failure<TaskColumnTransitionOutcome>(CommonErrors.NotFound);

        // Bổ sung cuối #3: Nếu cột nguồn đã thay đổi so với lúc xác định khóa -> trả 409 Conflict
        if (before.ColumnId != expectedSourceColumnId)
        {
            return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                "Task.ColumnChanged",
                "Công việc vừa được người khác chuyển sang cột khác. Vui lòng tải lại.",
                ErrorType.Conflict));
        }

        // TH3: Nếu là luồng Duyệt/Từ chối và trạng thái không còn Review -> trả 409 Conflict
        if (request.RequireReviewStatus && before.Status != TaskStatusEnum.Review)
        {
            return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                "Task.AlreadyReviewed",
                "Công việc này đã được xử lý trước đó. Vui lòng tải lại.",
                ErrorType.Conflict));
        }

        // Gán OriginalValue cho xmin nếu client/request có gửi Version
        if (request.ExpectedVersion.HasValue && request.ExpectedVersion.Value > 0)
        {
            _taskItemRepository.SetOriginalVersion(before, request.ExpectedVersion.Value);
        }

        var column = await _columnRepository.GetByIdAsync(request.TargetColumnId, cancellationToken);
        if (column is null)
            return Result.Failure<TaskColumnTransitionOutcome>(CommonErrors.NotFound);

        if (column.BoardId != before.BoardId)
        {
            return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                "Task.ColumnDifferentBoard",
                "Cột đích không thuộc cùng bảng Kanban với công việc này.",
                ErrorType.Validation));
        }

        var project = await _projectRepository.GetByIdAsync(before.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure<TaskColumnTransitionOutcome>(ProjectErrors.ProjectNotFound);

        bool isManager = project.ManagerId == currentUserId ||
                         await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId, cancellationToken);
        bool isAdmin = _currentUser.IsAdmin;

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.MoveTask, isAdmin || isManager);
        if (guardResult.IsFailure)
            return Result.Failure<TaskColumnTransitionOutcome>(guardResult.Error);

        if (request.RequireManagerOrAdmin && !isAdmin && !isManager)
        {
            return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                "Task.ReviewApprovalRequired",
                "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền phê duyệt hoặc yêu cầu chỉnh sửa lại công việc từ bước Kiểm duyệt (Review).",
                ErrorType.Forbidden));
        }

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(before.ProjectId, currentUserId, cancellationToken);
        if (memberCheck.IsFailure)
            return Result.Failure<TaskColumnTransitionOutcome>(memberCheck.Error);

        var statusResult = TaskStatusMapper.FromColumnType(column.ColumnType);
        if (statusResult.IsFailure)
            return Result.Failure<TaskColumnTransitionOutcome>(statusResult.Error);

        var newStatus = statusResult.Value;
        var oldColumnId = before.ColumnId;
        var oldStatus = before.Status;
        var isChangingColumn = oldColumnId != request.TargetColumnId;

        if (!isAdmin && !isManager)
        {
            var permissions = await TaskPermissionGuard.EvaluateAsync(
                before,
                _currentUser,
                _projectAccessService,
                cancellationToken,
                knownMemberOrManager: true);

            if (permissions.IsViewerOnly)
                return Result.Failure<TaskColumnTransitionOutcome>(TaskPermissionGuard.ViewerForbidden("di chuyển công việc"));

            if (oldStatus == TaskStatusEnum.Review && newStatus == TaskStatusEnum.Done)
            {
                return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                    "Task.ReviewApprovalRequired",
                    "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền phê duyệt hoàn thành công việc từ bước Kiểm duyệt (Review).",
                    ErrorType.Forbidden));
            }

            if (!permissions.CanMoveTask)
                return Result.Failure<TaskColumnTransitionOutcome>(TaskPermissionGuard.MoveTaskForbidden);
        }

        if (project.Status == Domain.Enums.ProjectManagementEnum.ProjectStatus.Planning &&
            (isChangingColumn || newStatus != TaskStatusEnum.Todo))
        {
            return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                "Project.PlanningExecutionLocked",
                "Dự án đang ở giai đoạn Lên kế hoạch. Chỉ cho phép sắp xếp công việc trong cột Cần làm; Quản lý dự án cần kích hoạt dự án sang Đang hoạt động trước khi thực hiện công việc.",
                ErrorType.Validation));
        }

        if (oldStatus == TaskStatusEnum.Todo && newStatus == TaskStatusEnum.Review)
        {
            return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                "Task.CannotSkipInProgress",
                "Công việc cần được chuyển sang cột Đang thực hiện trước khi gửi sang Chờ duyệt.",
                ErrorType.Validation));
        }

        // Kiểm tra WIP khi đã giữ khóa dòng cột đích
        if (isChangingColumn)
        {
            var wipResult = await _wipLimitChecker.EnsureCanAddAsync(
                column,
                additionalCount: 1,
                excludeTaskId: before.Id,
                cancellationToken: cancellationToken);
            if (wipResult.IsFailure)
                return Result.Failure<TaskColumnTransitionOutcome>(wipResult.Error);
        }

        // Luật phụ thuộc Finish-to-Start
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
                    return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                        "Task.PredecessorIncomplete",
                        $"Không thể chuyển công việc sang '{column.Name}' vì công việc tiền nhiệm '{predTask.Title}' chưa hoàn thành. Vui lòng hoàn thành công việc tiền nhiệm trước.",
                        ErrorType.Validation));
                }
            }
        }

        bool isSelfApprovalByAdminOrPm = false;
        int incompleteChecklistItemCount = 0;
        if (newStatus == TaskStatusEnum.Done && oldStatus != TaskStatusEnum.Done)
        {
            var subtasks = await _taskItemRepository.GetSubtasksAsync(request.TaskId, cancellationToken);
            var incompleteSubtask = subtasks.FirstOrDefault(s => !s.IsDeleted && s.Status != TaskStatusEnum.Done);
            if (incompleteSubtask is not null)
            {
                return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                    "Task.SubtasksIncomplete",
                    $"Không thể hoàn thành công việc vì còn công việc con '{incompleteSubtask.Title}' chưa hoàn thành.",
                    ErrorType.Validation));
            }

            var checklists = await _checklistRepository.GetByTaskIdAsync(request.TaskId, cancellationToken);
            if (checklists is not null)
            {
                incompleteChecklistItemCount = checklists
                    .Where(c => !c.IsDeleted)
                    .Sum(c => c.Items.Count(i => !i.IsDeleted && !i.IsCompleted));
            }

            if (oldStatus != TaskStatusEnum.Review)
            {
                return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                    "Task.MustPassReviewBeforeDone",
                    "Công việc phải đi qua bước Kiểm duyệt (Review) trước khi chuyển sang Hoàn thành (Done). Không cho phép kéo trực tiếp từ cột khác sang Done.",
                    ErrorType.Validation));
            }

            if (!isManager && !isAdmin)
            {
                return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                    "Task.ReviewApprovalRequired",
                    "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền phê duyệt hoàn thành công việc từ bước Kiểm duyệt (Review).",
                    ErrorType.Forbidden));
            }

            bool isActiveAssignee = before.Assignees.Any(a => a.IsActive && a.EmployeeId == currentUserId);
            if (isActiveAssignee)
                isSelfApprovalByAdminOrPm = true;
        }

        if (oldStatus == TaskStatusEnum.Review &&
            newStatus != TaskStatusEnum.Review &&
            newStatus != TaskStatusEnum.Done)
        {
            if (!isAdmin && !isManager)
            {
                return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                    "Task.ReviewWithdrawForbidden",
                    "Công việc đang chờ kiểm duyệt (Review). Nhân viên không được tự ý rút công việc ra khỏi bước Kiểm duyệt.",
                    ErrorType.Forbidden));
            }

            if (newStatus != TaskStatusEnum.InProgress || !request.IsReviewDecisionTransition)
            {
                return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                    "Task.ReviewMustUseReject",
                    "Vui lòng sử dụng chức năng Từ chối kiểm duyệt (Reject) kèm lý do để trả công việc về Đang thực hiện (InProgress).",
                    ErrorType.Validation));
            }
        }

        if (oldStatus == TaskStatusEnum.Done && newStatus != TaskStatusEnum.Done)
        {
            if (!isAdmin && !isManager)
            {
                return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                    "Task.ReopenFromDoneForbidden",
                    "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền mở lại công việc đã hoàn thành.",
                    ErrorType.Forbidden));
            }

            if (newStatus != TaskStatusEnum.InProgress)
            {
                return Result.Failure<TaskColumnTransitionOutcome>(new Error(
                    "Task.ReopenMustReturnToInProgress",
                    "Khi mở lại công việc đã hoàn thành (Reopen), công việc phải được chuyển về trạng thái Đang thực hiện (InProgress).",
                    ErrorType.Validation));
            }
        }

        var task = await _taskItemRepository.ReorderAsync(
            request.TargetColumnId,
            request.TaskId,
            request.Position,
            newStatus,
            cancellationToken);

        if (task is null)
            return Result.Failure<TaskColumnTransitionOutcome>(CommonErrors.NotFound);

        // Gán lại OriginalValue trên entity trả về (nếu ReorderAsync lấy instance khác)
        if (request.ExpectedVersion.HasValue && request.ExpectedVersion.Value > 0)
        {
            _taskItemRepository.SetOriginalVersion(task, request.ExpectedVersion.Value);
        }

        if (oldStatus != newStatus)
        {
            await _checklistRepository.RecalculateTaskProgressAsync(task.Id, cancellationToken);
        }

        var outcome = new TaskColumnTransitionOutcome(
            Task: task,
            Project: project,
            OldColumnId: oldColumnId,
            OldStatus: oldStatus,
            NewStatus: newStatus,
            TargetColumnName: column.Name,
            NewVersion: _taskItemRepository.GetCurrentVersion(task),
            IsSelfApprovalByAdminOrPm: isSelfApprovalByAdminOrPm,
            IncompleteChecklistItemCount: incompleteChecklistItemCount);

        if (onBeforeSave is not null)
        {
            await onBeforeSave(outcome, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(outcome with { NewVersion = _taskItemRepository.GetCurrentVersion(task) });
    }
}
