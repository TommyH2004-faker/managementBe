using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Handle.Project.Command.RequestProjectActivation;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.ReviewApproval.ApproveTaskReview;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.ReviewApproval.RejectTaskReview;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
using Microsoft.Extensions.Options;
using Moq;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

public sealed class MoveTaskAndApprovalGateTests
{
    private static (Project project, KanbanBoard board, KanbanColumn todoCol, KanbanColumn inProgCol, KanbanColumn reviewCol, KanbanColumn doneCol) SetupBoard(Guid managerId, int doneWip = 0)
    {
        var project = Project.Create("P1", "Proj", "Desc", Guid.NewGuid(), managerId, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;
        project.Start();
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
        var inProgCol = KanbanColumn.Create(board.Id, "InProgress", ColumnType.InProgress, 1).Value!;
        var reviewCol = KanbanColumn.Create(board.Id, "Review", ColumnType.Review, 2).Value!;
        var doneCol = KanbanColumn.Create(board.Id, "Done", ColumnType.Done, 3).Value!;
        if (doneWip > 0) doneCol.SetWipLimit(doneWip);
        return (project, board, todoCol, inProgCol, reviewCol, doneCol);
    }

    private static TaskItem CreateTaskInColumn(Project project, KanbanBoard board, KanbanColumn col, TaskStatusEnum status, Guid reporterId, params Guid[] assignees)
    {
        var task = TaskItem.Create(project.Id, board.Id, col.Id, "Task A", "Desc", TaskType.Task, TaskPriority.Medium, reporterId, null, null).Value!;
        task.ChangeStatus(status);
        foreach (var a in assignees)
            task.AddAssignee(a, reporterId);
        return task;
    }

    private static MoveTaskCommandHandler BuildHandler(
        Project project,
        TaskItem task,
        KanbanColumn targetCol,
        Guid actorId,
        bool isAdmin,
        bool isMember = true,
        bool wipExceeded = false,
        IReadOnlyList<TaskDependency>? predecessors = null,
        TaskItem? predTask = null,
        IReadOnlyList<TaskItem>? subtasks = null,
        Mock<IActivityTrail>? activityMock = null,
        Mock<IPublisher>? publisherMock = null,
        TaskRulesOptions? taskRules = null,
        Mock<IChecklistRepository>? checklistRepositoryMock = null)
    {
        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        if (predTask is not null)
            taskRepo.Setup(r => r.GetByIdAsync(predTask.Id, It.IsAny<CancellationToken>())).ReturnsAsync(predTask);
        taskRepo.Setup(r => r.GetSubtasksAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(subtasks ?? Array.Empty<TaskItem>());
        taskRepo.Setup(r => r.ReorderAsync(targetCol.Id, task.Id, It.IsAny<int>(), It.IsAny<TaskStatusEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid colId, Guid _, int pos, TaskStatusEnum newSt, CancellationToken _) =>
            {
                task.MoveToColumn(colId, pos, newSt);
                return task;
            });

        var checklistRepo = checklistRepositoryMock ?? new Mock<IChecklistRepository>();
        checklistRepo.Setup(r => r.GetByTaskIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Checklist>());

        var depRepo = new Mock<ITaskDependencyRepository>();
        depRepo.Setup(r => r.GetPredecessorsAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(predecessors ?? Array.Empty<TaskDependency>());

        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, actorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(isMember ? Result.Success() : Result.Failure(new Error("Project.NotMember", "Not member", ErrorType.Forbidden)));
        access.Setup(a => a.IsProjectManagerAsync(project.Id, actorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project.ManagerId == actorId);

        var wip = new Mock<IWipLimitChecker>();
        wip.Setup(w => w.EnsureCanAddAsync(targetCol, 1, task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(wipExceeded ? Result.Failure(new Error("Task.WipLimitExceeded", "WIP exceeded", ErrorType.Validation)) : Result.Success());

        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(c => c.GetByIdAsync(targetCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(targetCol);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(actorId);
        currentUser.Setup(u => u.IsAdmin).Returns(isAdmin);

        return new MoveTaskCommandHandler(
            taskRepo.Object,
            checklistRepo.Object,
            depRepo.Object,
            projRepo.Object,
            access.Object,
            wip.Object,
            new Mock<IAuditTrail>().Object,
            (activityMock ?? new Mock<IActivityTrail>()).Object,
            colRepo.Object,
            new Mock<IUnitOfWork>().Object,
            currentUser.Object,
            (publisherMock ?? new Mock<IPublisher>()).Object,
            Options.Create(taskRules ?? new TaskRulesOptions()));
    }

    [Theory]
    [InlineData(TaskStatusEnum.Todo, true)]       // Ngay cả Admin cũng bị chặn Todo -> Done
    [InlineData(TaskStatusEnum.InProgress, true)] // Ngay cả Admin cũng bị chặn InProgress -> Done
    [InlineData(TaskStatusEnum.InProgress, false)]
    public async Task MoveTask_DirectToDone_WithoutReview_IsAlwaysBlocked(TaskStatusEnum startStatus, bool isAdmin)
    {
        var managerId = Guid.NewGuid();
        var (project, board, todoCol, inProgCol, _, doneCol) = SetupBoard(managerId);
        var srcCol = startStatus == TaskStatusEnum.Todo ? todoCol : inProgCol;
        var task = CreateTaskInColumn(project, board, srcCol, startStatus, managerId);

        var handler = BuildHandler(project, task, doneCol, managerId, isAdmin);
        var result = await handler.Handle(new MoveTaskCommand(task.Id, doneCol.Id, 0), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Task.MustPassReviewBeforeDone", result.Error.Code);
    }

    [Fact]
    public async Task MoveTask_ReviewToDone_ByReporterWhoIsNotPmOrAdmin_IsForbidden()
    {
        var managerId = Guid.NewGuid();
        var reporterId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var (project, board, _, _, reviewCol, doneCol) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, reporterId, assigneeId);

        var handler = BuildHandler(project, task, doneCol, reporterId, isAdmin: false);
        var result = await handler.Handle(new MoveTaskCommand(task.Id, doneCol.Id, 0), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Task.ReviewApprovalRequired", result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal(TaskStatusEnum.Review, task.Status);
    }

    [Fact]
    public async Task MoveTask_ReviewToDone_ReporterSelfApproval_IsBlockedWithReviewApprovalRequired()
    {
        var managerId = Guid.NewGuid();
        var employeeId = Guid.NewGuid(); // tự tạo (Reporter) + tự giao (Assignee), KHÔNG phải Admin/PM
        var (project, board, _, _, reviewCol, doneCol) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, employeeId, employeeId);

        var handler = BuildHandler(project, task, doneCol, employeeId, isAdmin: false);
        var result = await handler.Handle(new MoveTaskCommand(task.Id, doneCol.Id, 0), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Task.ReviewApprovalRequired", result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    [Fact]
    public async Task MoveTask_ReviewToDone_AdminOrPmSelfApproval_SucceedsAndRecordsActivityTrail()
    {
        var managerId = Guid.NewGuid();
        var (project, board, _, _, reviewCol, doneCol) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, managerId, managerId);

        var activityMock = new Mock<IActivityTrail>();
        var handler = BuildHandler(project, task, doneCol, managerId, isAdmin: false, activityMock: activityMock);
        var result = await handler.Handle(new MoveTaskCommand(task.Id, doneCol.Id, 0), CancellationToken.None);

        Assert.True(result.IsSuccess);
        activityMock.Verify(a => a.RecordAsync(
            ActivityType.TaskMoved,
            task.Id,
            It.Is<string>(s => s.Contains("Tự duyệt")),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MoveTask_ReopeningDoneTask_RecalculatesProgress()
    {
        var managerId = Guid.NewGuid();
        var (project, board, _, inProgressCol, _, doneCol) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, doneCol, TaskStatusEnum.Done, managerId);
        var checklistRepository = new Mock<IChecklistRepository>();
        var handler = BuildHandler(
            project,
            task,
            inProgressCol,
            managerId,
            isAdmin: false,
            checklistRepositoryMock: checklistRepository);

        var result = await handler.Handle(
            new MoveTaskCommand(task.Id, inProgressCol.Id, 0),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        checklistRepository.Verify(
            repository => repository.RecalculateTaskProgressAsync(task.Id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MoveTask_WhenWipLimitExceeded_IsBlocked()
    {
        var managerId = Guid.NewGuid();
        var (project, board, todoCol, inProgCol, _, _) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId);

        var handler = BuildHandler(project, task, inProgCol, managerId, isAdmin: false, wipExceeded: true);
        var result = await handler.Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Task.WipLimitExceeded", result.Error.Code);
    }

    [Fact]
    public async Task MoveTask_DefaultConfig_AllowsInProgressWhenPredecessorUnfinished_AndBlocksDone()
    {
        var managerId = Guid.NewGuid();
        var (project, board, todoCol, inProgCol, reviewCol, doneCol) = SetupBoard(managerId);
        var pred = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.InProgress, managerId);
        var succ = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId);
        var dep = TaskDependency.Create(pred.Id, succ.Id, DependencyType.FinishToStart, managerId).Value!;

        // S1: Mặc định BlockStartWhenPredecessorUnfinished = false -> kéo sang InProgress được phép
        var toInProgressHandler = BuildHandler(project, succ, inProgCol, managerId, isAdmin: false, predecessors: new[] { dep }, predTask: pred);
        var toInProgressResult = await toInProgressHandler.Handle(new MoveTaskCommand(succ.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(toInProgressResult.IsSuccess);

        // Kéo sang Done khi tiền nhiệm chưa Done VẪN bị chặn
        var succInReview = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, managerId);
        var dep2 = TaskDependency.Create(pred.Id, succInReview.Id, DependencyType.FinishToStart, managerId).Value!;
        var toDoneHandler = BuildHandler(project, succInReview, doneCol, managerId, isAdmin: true, predecessors: new[] { dep2 }, predTask: pred);
        var toDoneResult = await toDoneHandler.Handle(new MoveTaskCommand(succInReview.Id, doneCol.Id, 0), CancellationToken.None);
        Assert.True(toDoneResult.IsFailure);
        Assert.Equal("Task.PredecessorIncomplete", toDoneResult.Error.Code);

        // Công tắc cấu hình BlockStartWhenPredecessorUnfinished = true vẫn hoạt động khi bật lên
        var strictSucc = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId);
        var strictDep = TaskDependency.Create(pred.Id, strictSucc.Id, DependencyType.FinishToStart, managerId).Value!;
        var strictHandler = BuildHandler(
            project, strictSucc, inProgCol, managerId, isAdmin: false,
            predecessors: new[] { strictDep }, predTask: pred,
            taskRules: new TaskRulesOptions { BlockStartWhenPredecessorUnfinished = true });
        var strictRes = await strictHandler.Handle(new MoveTaskCommand(strictSucc.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(strictRes.IsFailure);
        Assert.Equal("Task.PredecessorIncomplete", strictRes.Error.Code);
    }

    [Fact]
    public async Task MoveTask_ParentToDone_WhenSubtaskIncomplete_IsBlocked()
    {
        var managerId = Guid.NewGuid();
        var (project, board, todoCol, _, reviewCol, doneCol) = SetupBoard(managerId);
        var parent = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, managerId);
        var child = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId);
        child.SetParent(parent.Id);

        var handler = BuildHandler(project, parent, doneCol, managerId, isAdmin: true, subtasks: new[] { child });
        var result = await handler.Handle(new MoveTaskCommand(parent.Id, doneCol.Id, 0), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Task.SubtasksIncomplete", result.Error.Code);
    }

    [Fact]
    public async Task MoveTask_Outsider_IsBlockedByMembershipCheck()
    {
        var managerId = Guid.NewGuid();
        var outsiderId = Guid.NewGuid();
        var (project, board, todoCol, inProgCol, _, _) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId);

        var handler = BuildHandler(project, task, inProgCol, outsiderId, isAdmin: false, isMember: false);
        var result = await handler.Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Project.NotMember", result.Error.Code);
    }

    [Fact]
    public async Task RejectTaskReview_RequiresMin5Chars_SuppressesMovedNotification_AndSendsSingleTaskRejected()
    {
        var managerId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var (project, board, _, inProgCol, reviewCol, _) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, managerId, assigneeId);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(c => c.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanColumn> { inProgCol, reviewCol });

        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<MoveTaskCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var resolver = new Mock<ITaskNotificationRecipientResolver>();
        resolver.Setup(r => r.ResolveActiveAssigneesAsync(task.Id, managerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { assigneeId });

        var notifService = new Mock<INotificationService>();

        var handler = new RejectTaskReviewCommandHandler(
            taskRepo.Object, colRepo.Object, projRepo.Object, currentUser.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            mediator.Object, resolver.Object, notifService.Object, new Mock<IUnitOfWork>().Object);

        // 1. Lý do < 5 ký tự -> bị chặn
        var shortRes = await handler.Handle(new RejectTaskReviewCommand(task.Id, "Sai"), CancellationToken.None);
        Assert.True(shortRes.IsFailure);
        Assert.Equal("Task.RejectReasonTooShort", shortRes.Error.Code);

        // 2. Lý do hợp lệ -> MoveTaskCommand có SuppressMovedNotification=true và chỉ bắn 1 TASK_REJECTED
        var okRes = await handler.Handle(new RejectTaskReviewCommand(task.Id, "Cần bổ sung unit test cho trường hợp biên"), CancellationToken.None);
        Assert.True(okRes.IsSuccess);

        mediator.Verify(m => m.Send(
            It.Is<MoveTaskCommand>(c => c.TaskId == task.Id && c.ColumnId == inProgCol.Id && c.SuppressMovedNotification),
            It.IsAny<CancellationToken>()), Times.Once);

        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), NotificationType.Task, NotificationPriority.High,
            managerId, It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { assigneeId })),
            task.Id, null, null, project.Id, board.Id, "TASK_REJECTED", null, true,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PlanningProject_AllowsMovingToInProgress_AndTodoReorder()
    {
        var managerId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var project = Project.Create("P-PLAN", "Planning Proj", "Desc", Guid.NewGuid(), managerId, DateTime.UtcNow, DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;
        // Project remains in ProjectStatus.Planning
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
        var inProgCol = KanbanColumn.Create(board.Id, "InProgress", ColumnType.InProgress, 1).Value!;
        var task = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId, employeeId);

        // 1. Cross-column move Todo -> InProgress is allowed even while project is in Planning
        var moveHandler = BuildHandler(project, task, inProgCol, employeeId, isAdmin: false);
        var moveRes = await moveHandler.Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(moveRes.IsSuccess);

        // 2. Reordering inside Todo column remains allowed while Planning
        var reorderTask = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId, employeeId);
        var reorderHandler = BuildHandler(project, reorderTask, todoCol, employeeId, isAdmin: false);
        var reorderRes = await reorderHandler.Handle(new MoveTaskCommand(reorderTask.Id, todoCol.Id, 2), CancellationToken.None);
        Assert.True(reorderRes.IsSuccess);
    }

    [Fact]
    public async Task ActiveProject_AllowsTodoToReview_AndStillEnforcesWipAndPredecessor()
    {
        var managerId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var (project, board, todoCol, _, reviewCol, _) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId, assigneeId);

        // 1. Todo -> Review thành công cho người có quyền
        var okHandler = BuildHandler(project, task, reviewCol, assigneeId, isAdmin: false);
        var okRes = await okHandler.Handle(new MoveTaskCommand(task.Id, reviewCol.Id, 0), CancellationToken.None);
        Assert.True(okRes.IsSuccess);
        Assert.Equal(TaskStatusEnum.Review, task.Status);

        // 2. Todo -> Review vẫn bị chặn khi cột Review vượt WIP
        var taskWip = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId, assigneeId);
        var wipHandler = BuildHandler(project, taskWip, reviewCol, assigneeId, isAdmin: false, wipExceeded: true);
        var wipRes = await wipHandler.Handle(new MoveTaskCommand(taskWip.Id, reviewCol.Id, 0), CancellationToken.None);
        Assert.True(wipRes.IsFailure);
        Assert.Equal("Task.WipLimitExceeded", wipRes.Error.Code);

        // 3. Todo -> Review vẫn bị chặn tiền nhiệm khi BlockStartWhenPredecessorUnfinished = true
        var pred = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.InProgress, managerId, assigneeId);
        var succ = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId, assigneeId);
        var dep = TaskDependency.Create(pred.Id, succ.Id, DependencyType.FinishToStart, managerId).Value!;
        var predHandler = BuildHandler(
            project, succ, reviewCol, assigneeId, isAdmin: false,
            predecessors: new[] { dep }, predTask: pred,
            taskRules: new TaskRulesOptions { BlockStartWhenPredecessorUnfinished = true });
        var predRes = await predHandler.Handle(new MoveTaskCommand(succ.Id, reviewCol.Id, 0), CancellationToken.None);
        Assert.True(predRes.IsFailure);
        Assert.Equal("Task.PredecessorIncomplete", predRes.Error.Code);
    }

    [Fact]
    public async Task ApproveTaskReview_FailsWithConflict_WhenAssigneeJustWithdrewTaskFromReview()
    {
        var managerId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var (project, board, _, inProgCol, reviewCol, doneCol) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, managerId, assigneeId);

        // 1. Assignee vừa tự rút công việc từ Review về InProgress
        var withdrawHandler = BuildHandler(project, task, inProgCol, assigneeId, isAdmin: false);
        var withdrawRes = await withdrawHandler.Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(withdrawRes.IsSuccess);
        Assert.Equal(TaskStatusEnum.InProgress, task.Status);

        // 2. PM bấm Duyệt (Approve) ngay sau đó -> phải thất bại 409 Conflict (Task.AlreadyReviewed)
        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(c => c.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanColumn> { inProgCol, reviewCol, doneCol });
        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var approveHandler = new ApproveTaskReviewCommandHandler(
            taskRepo.Object, colRepo.Object, projRepo.Object, currentUser.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IMediator>().Object, new Mock<IUnitOfWork>().Object);

        var approveRes = await approveHandler.Handle(new ApproveTaskReviewCommand(task.Id), CancellationToken.None);
        Assert.True(approveRes.IsFailure);
        Assert.Equal("Task.AlreadyReviewed", approveRes.Error.Code);
        Assert.Equal(ErrorType.Conflict, approveRes.Error.Type);
    }

    [Fact]
    public async Task MovingLastTaskToDone_DoesNotAutoCompleteProject()
    {
        var managerId = Guid.NewGuid();
        var (project, board, _, _, reviewCol, doneCol) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, managerId, managerId);

        var handler = BuildHandler(project, task, doneCol, managerId, isAdmin: false);
        var res = await handler.Handle(new MoveTaskCommand(task.Id, doneCol.Id, 0), CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Equal(TaskStatusEnum.Done, task.Status);
        // C: Hoàn thành hết task KHÔNG tự động đổi trạng thái dự án sang Completed
        Assert.Equal(ProjectStatus.Active, project.Status);
    }

    [Fact]
    public async Task ConcurrentWithdrawAndApprove_SerializesViaColumnLock_AndRejectsStaleVersionWith409()
    {
        var managerId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var (project, board, _, inProgCol, reviewCol, doneCol) = SetupBoard(managerId);
        var task = TaskItem.Create(project.Id, board.Id, reviewCol.Id, "Race Review Task", "Desc", TaskType.Task, TaskPriority.Medium, managerId, null, null).Value!;
        task.MoveToColumn(reviewCol.Id, 0, TaskStatusEnum.Review);
        task.AddAssignee(assigneeId, managerId);
        uint liveVersion = 10;

        // Khóa cột theo đúng thứ tự Id tăng dần (mô phỏng chính xác SELECT ... FOR UPDATE trên KanbanColumns)
        var columnLocks = new Dictionary<Guid, SemaphoreSlim>
        {
            [inProgCol.Id] = new(1, 1),
            [reviewCol.Id] = new(1, 1),
            [doneCol.Id] = new(1, 1),
        };

        var guardMock = new Mock<IColumnConcurrencyGuard>();
        guardMock.Setup(g => g.ExecuteWithColumnLocksAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Func<CancellationToken, Task<Result<TaskColumnTransitionOutcome>>>>(),
                It.IsAny<CancellationToken>()))
            .Returns(async (IEnumerable<Guid> colIds, Func<CancellationToken, Task<Result<TaskColumnTransitionOutcome>>> work, CancellationToken ct) =>
            {
                var ordered = colIds.Where(id => id != Guid.Empty).Distinct().OrderBy(id => id).ToList();
                foreach (var id in ordered)
                    await columnLocks[id].WaitAsync(ct);
                try
                {
                    return await work(ct);
                }
                finally
                {
                    for (var i = ordered.Count - 1; i >= 0; i--)
                        columnLocks[ordered[i]].Release();
                }
            });

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        taskRepo.Setup(r => r.GetSubtasksAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskItem>());
        taskRepo.Setup(r => r.GetCurrentVersion(task)).Returns(() => liveVersion);
        taskRepo.Setup(r => r.ReorderAsync(It.IsAny<Guid>(), task.Id, It.IsAny<int>(), It.IsAny<TaskStatusEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid colId, Guid _, int pos, TaskStatusEnum newSt, CancellationToken _) =>
            {
                task.MoveToColumn(colId, pos, newSt);
                return task;
            });

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => Interlocked.Increment(ref liveVersion))
            .ReturnsAsync(1);

        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(c => c.GetByIdAsync(inProgCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(inProgCol);
        colRepo.Setup(c => c.GetByIdAsync(reviewCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(reviewCol);
        colRepo.Setup(c => c.GetByIdAsync(doneCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doneCol);
        colRepo.Setup(c => c.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<KanbanColumn> { inProgCol, reviewCol, doneCol });

        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());
        access.Setup(a => a.IsProjectManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        access.Setup(a => a.IsProjectManagerAsync(project.Id, assigneeId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var wip = new Mock<IWipLimitChecker>();
        wip.Setup(w => w.EnsureCanAddAsync(It.IsAny<KanbanColumn>(), 1, task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());
        var clRepo = new Mock<IChecklistRepository>();
        clRepo.Setup(c => c.GetByTaskIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Checklist>());
        var depRepo = new Mock<ITaskDependencyRepository>();
        depRepo.Setup(d => d.GetPredecessorsAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskDependency>());

        var assigneeUser = new Mock<ICurrentUser>();
        assigneeUser.Setup(u => u.UserId).Returns(assigneeId);
        var pmUser = new Mock<ICurrentUser>();
        pmUser.Setup(u => u.UserId).Returns(managerId);

        var assigneeTransition = new TaskColumnTransitionService(
            taskRepo.Object, clRepo.Object, depRepo.Object, projRepo.Object, access.Object,
            wip.Object, colRepo.Object, uow.Object, assigneeUser.Object, guardMock.Object);
        var pmTransition = new TaskColumnTransitionService(
            taskRepo.Object, clRepo.Object, depRepo.Object, projRepo.Object, access.Object,
            wip.Object, colRepo.Object, uow.Object, pmUser.Object, guardMock.Object);

        var withdrawHandler = new MoveTaskCommandHandler(
            taskRepo.Object, clRepo.Object, depRepo.Object, projRepo.Object, access.Object, wip.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, colRepo.Object, uow.Object,
            assigneeUser.Object, new Mock<IPublisher>().Object, transitionService: assigneeTransition);

        var approveHandler = new ApproveTaskReviewCommandHandler(
            taskRepo.Object, colRepo.Object, projRepo.Object, pmUser.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IMediator>().Object, uow.Object, access.Object, pmTransition);

        // Ca 1: Bắn đồng thời Rút (Withdraw) và Duyệt (Approve) cùng version 10 -> đúng 1 thắng, 1 nhận 409 Conflict
        var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tWithdraw = Task.Run(async () =>
        {
            await startGate.Task;
            return await withdrawHandler.Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0, Version: 10), CancellationToken.None);
        });
        var tApprove = Task.Run(async () =>
        {
            await startGate.Task;
            return await approveHandler.Handle(new ApproveTaskReviewCommand(task.Id, Version: 10), CancellationToken.None);
        });

        startGate.SetResult();
        var results = await Task.WhenAll(tWithdraw, tApprove);

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        var loser = Assert.Single(results, r => r.IsFailure);
        Assert.Equal(ErrorType.Conflict, loser.Error.Type);
        Assert.Equal(11u, liveVersion);

        if (results[0].IsSuccess)
            Assert.Equal(TaskStatusEnum.InProgress, task.Status);
        else
            Assert.Equal(TaskStatusEnum.Done, task.Status);

        // Ca 2: Nếu task đã Done ở version 11, một PM khác dùng giao diện cũ (stale Version=10) kéo về InProgress -> bị chặn 409 Task.ConcurrencyConflict (không vô tình Reopen!)
        task.MoveToColumn(doneCol.Id, 0, TaskStatusEnum.Done);
        liveVersion = 11;
        var pmMoveHandler = new MoveTaskCommandHandler(
            taskRepo.Object, clRepo.Object, depRepo.Object, projRepo.Object, access.Object, wip.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, colRepo.Object, uow.Object,
            pmUser.Object, new Mock<IPublisher>().Object, transitionService: pmTransition);

        var staleMove = await pmMoveHandler.Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0, Version: 10), CancellationToken.None);
        Assert.True(staleMove.IsFailure);
        Assert.Equal("Task.ConcurrencyConflict", staleMove.Error.Code);
        Assert.Equal(ErrorType.Conflict, staleMove.Error.Type);
        Assert.Equal(TaskStatusEnum.Done, task.Status);
    }

    [Fact]
    public async Task MoveTask_WithdrawFromReview_RecordsTaskReviewWithdrawnWhenOtherUserMoves_AndTaskMovedWhenAssigneeSelfWithdraws()
    {
        var managerId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var (project, board, _, inProgCol, reviewCol, _) = SetupBoard(managerId);

        // 1. PM (không phải assignee) kéo thẻ khỏi Review về InProgress -> ghi ActivityType.TaskReviewWithdrawn
        var taskByPm = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, managerId, assigneeId);
        var pmActivity = new Mock<IActivityTrail>();
        var pmHandler = BuildHandler(project, taskByPm, inProgCol, managerId, isAdmin: false, activityMock: pmActivity);
        var pmRes = await pmHandler.Handle(new MoveTaskCommand(taskByPm.Id, inProgCol.Id, 0), CancellationToken.None);

        Assert.True(pmRes.IsSuccess);
        pmActivity.Verify(a => a.RecordAsync(
            ActivityType.TaskReviewWithdrawn,
            taskByPm.Id,
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Once);

        // 2. Chính assignee tự kéo thẻ khỏi Review về InProgress -> chỉ ghi ActivityType.TaskMoved (không tạo vòng duyệt mới)
        var taskByAssignee = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, managerId, assigneeId);
        var empActivity = new Mock<IActivityTrail>();
        var empHandler = BuildHandler(project, taskByAssignee, inProgCol, assigneeId, isAdmin: false, activityMock: empActivity);
        var empRes = await empHandler.Handle(new MoveTaskCommand(taskByAssignee.Id, inProgCol.Id, 0), CancellationToken.None);

        Assert.True(empRes.IsSuccess);
        empActivity.Verify(a => a.RecordAsync(
            ActivityType.TaskMoved,
            taskByAssignee.Id,
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Once);
        empActivity.Verify(a => a.RecordAsync(
            ActivityType.TaskReviewWithdrawn,
            It.IsAny<Guid>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RequestProjectActivation_EnforcesOneTimeAntiSpamNotification()
    {
        var managerId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var project = Project.Create("P-REQ", "Req Proj", "Desc", Guid.NewGuid(), managerId, DateTime.UtcNow, DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;

        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, employeeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var alreadySent = false;
        var notifRepo = new Mock<INotificationRepository>();
        notifRepo.Setup(r => r.ExistsByDeduplicationKeyAsync(
                It.Is<string>(k => k.StartsWith($"project-activate-req:{project.Id}")),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => alreadySent);

        var notifService = new Mock<INotificationService>();
        notifService.Setup(s => s.SendToEmployeesAsync(
                It.IsAny<string>(), It.IsAny<string>(), NotificationType.Project, NotificationPriority.High,
                employeeId, It.IsAny<IEnumerable<Guid>>(), null, null, null, project.Id, null,
                "PROJECT_ACTIVATION_REQUESTED",
                It.Is<string>(k => k.StartsWith($"project-activate-req:{project.Id}")),
                It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback(() => alreadySent = true)
            .Returns(Task.CompletedTask);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(employeeId);

        var handler = new RequestProjectActivationCommandHandler(
            projRepo.Object,
            access.Object,
            notifRepo.Object,
            notifService.Object,
            new Mock<IDepartmentRepository>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            currentUser.Object);

        // First call succeeds and sends notification
        var first = await handler.Handle(new RequestProjectActivationCommand(project.Id), CancellationToken.None);
        Assert.True(first.IsSuccess);

        // Second call is rejected with 409 anti-spam error
        var second = await handler.Handle(new RequestProjectActivationCommand(project.Id), CancellationToken.None);
        Assert.True(second.IsFailure);
        Assert.Equal("Project.ActivationAlreadyRequested", second.Error.Code);
    }
}
