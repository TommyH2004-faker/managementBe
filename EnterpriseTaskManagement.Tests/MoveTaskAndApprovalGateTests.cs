using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Handle.Project.Command.RequestProjectActivation;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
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
    public async Task PlanningProject_BlocksCrossColumnMove_AllowsTodoReorder()
    {
        var managerId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var project = Project.Create("P-PLAN", "Planning Proj", "Desc", Guid.NewGuid(), managerId, DateTime.UtcNow, DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;
        // Project remains in ProjectStatus.Planning
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
        var inProgCol = KanbanColumn.Create(board.Id, "InProgress", ColumnType.InProgress, 1).Value!;
        var task = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId, employeeId);

        // 1. Cross-column move Todo -> InProgress must be blocked while Planning
        var blockedHandler = BuildHandler(project, task, inProgCol, employeeId, isAdmin: false);
        var blockedRes = await blockedHandler.Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(blockedRes.IsFailure);
        Assert.Equal("Project.PlanningExecutionLocked", blockedRes.Error.Code);

        // 2. Reordering inside Todo column remains allowed while Planning
        var reorderHandler = BuildHandler(project, task, todoCol, employeeId, isAdmin: false);
        var reorderRes = await reorderHandler.Handle(new MoveTaskCommand(task.Id, todoCol.Id, 2), CancellationToken.None);
        Assert.True(reorderRes.IsSuccess);
    }

    [Fact]
    public async Task ActiveProject_BlocksSkippingDirectlyFromTodoToReview()
    {
        var managerId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var (project, board, todoCol, _, reviewCol, _) = SetupBoard(managerId);
        var task = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, managerId, assigneeId);

        var handler = BuildHandler(project, task, reviewCol, assigneeId, isAdmin: false);
        var res = await handler.Handle(new MoveTaskCommand(task.Id, reviewCol.Id, 0), CancellationToken.None);

        Assert.True(res.IsFailure);
        Assert.Equal("Task.CannotSkipInProgress", res.Error.Code);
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
