using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskMoveEvent;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Domain.Services;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

public sealed class WorkflowPhase3NotificationTests
{
    private static (Project project, KanbanBoard board, KanbanColumn todoCol, KanbanColumn inProgCol, KanbanColumn reviewCol, KanbanColumn doneCol) SetupBoard(Guid managerId)
    {
        var project = Project.Create("P3", "Project Phase3", "Desc", Guid.NewGuid(), managerId, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;
        project.Start();
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
        var inProgCol = KanbanColumn.Create(board.Id, "InProgress", ColumnType.InProgress, 1).Value!;
        var reviewCol = KanbanColumn.Create(board.Id, "Review", ColumnType.Review, 2).Value!;
        var doneCol = KanbanColumn.Create(board.Id, "Done", ColumnType.Done, 3).Value!;
        return (project, board, todoCol, inProgCol, reviewCol, doneCol);
    }

    private static MoveTaskCommandHandler BuildMoveHandler(
        Project project,
        TaskItem task,
        KanbanColumn targetCol,
        Guid actorId,
        Mock<IPublisher> publisherMock,
        Guid? fakeActivityId = null)
    {
        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        taskRepo.Setup(r => r.GetSubtasksAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskItem>());
        taskRepo.Setup(r => r.ReorderAsync(targetCol.Id, task.Id, It.IsAny<int>(), It.IsAny<TaskStatusEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid colId, Guid _, int pos, TaskStatusEnum newSt, CancellationToken _) =>
            {
                task.MoveToColumn(colId, pos, newSt);
                return task;
            });

        var checklistRepo = new Mock<IChecklistRepository>();
        checklistRepo.Setup(r => r.GetByTaskIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Checklist>());
        var depRepo = new Mock<ITaskDependencyRepository>();
        depRepo.Setup(r => r.GetPredecessorsAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskDependency>());
        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, actorId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());
        access.Setup(a => a.IsProjectManagerAsync(project.Id, actorId, It.IsAny<CancellationToken>())).ReturnsAsync(project.ManagerId == actorId);
        var wip = new Mock<IWipLimitChecker>();
        wip.Setup(w => w.EnsureCanAddAsync(targetCol, 1, task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());
        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(c => c.GetByIdAsync(targetCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(targetCol);
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(actorId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var activityMock = new Mock<IActivityTrail>();
        if (fakeActivityId.HasValue)
            activityMock.SetupGet(a => a.LastRecordedActivityId).Returns(fakeActivityId.Value);

        return new MoveTaskCommandHandler(
            taskRepo.Object, checklistRepo.Object, depRepo.Object, projRepo.Object, access.Object, wip.Object,
            new Mock<IAuditTrail>().Object, activityMock.Object, colRepo.Object, new Mock<IUnitOfWork>().Object,
            currentUser.Object, publisherMock.Object, Options.Create(new TaskRulesOptions()));
    }

    [Fact]
    public async Task TodoAndInProgressToggle_PublishesZeroNotifications()
    {
        var pmId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var (project, board, todoCol, inProgCol, _, _) = SetupBoard(pmId);
        var task = TaskItem.Create(project.Id, board.Id, todoCol.Id, "Task Toggle", "", TaskType.Task, TaskPriority.Medium, pmId, null, null).Value!;
        task.AddAssignee(employeeId, pmId);

        var publisher = new Mock<IPublisher>();

        // Todo -> InProgress
        var r1 = await BuildMoveHandler(project, task, inProgCol, employeeId, publisher)
            .Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(r1.IsSuccess);

        // InProgress -> Todo
        var r2 = await BuildMoveHandler(project, task, todoCol, employeeId, publisher)
            .Handle(new MoveTaskCommand(task.Id, todoCol.Id, 0), CancellationToken.None);
        Assert.True(r2.IsSuccess);

        publisher.Verify(p => p.Publish(It.IsAny<INotification>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SubmitReview_FromTodoOrInProgress_PublishesTaskSubmittedForReview_AndNoTaskMoved()
    {
        var pmId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var (project, board, todoCol, inProgCol, reviewCol, _) = SetupBoard(pmId);

        // 1. Todo -> Review trực tiếp được phép và bắn TaskSubmittedForReviewEvent
        var task1 = TaskItem.Create(project.Id, board.Id, todoCol.Id, "Task From Todo", "", TaskType.Task, TaskPriority.Medium, pmId, null, null).Value!;
        task1.AddAssignee(employeeId, pmId);
        var cycle1 = Guid.NewGuid();
        var pub1 = new Mock<IPublisher>();
        var res1 = await BuildMoveHandler(project, task1, reviewCol, employeeId, pub1, cycle1)
            .Handle(new MoveTaskCommand(task1.Id, reviewCol.Id, 0), CancellationToken.None);
        Assert.True(res1.IsSuccess);
        pub1.Verify(p => p.Publish(
            It.Is<TaskSubmittedForReviewEvent>(e => e.TaskId == task1.Id),
            It.IsAny<CancellationToken>()), Times.Once);
        pub1.Verify(p => p.Publish(It.IsAny<TaskMovedEvent>(), It.IsAny<CancellationToken>()), Times.Never);

        // 2. InProgress -> Review
        var task2 = TaskItem.Create(project.Id, board.Id, inProgCol.Id, "Task From InProg", "", TaskType.Task, TaskPriority.Medium, pmId, null, null).Value!;
        task2.AddAssignee(employeeId, pmId);
        task2.ChangeStatus(TaskStatusEnum.InProgress);
        var cycle2 = Guid.NewGuid();
        var pub2 = new Mock<IPublisher>();
        var res2 = await BuildMoveHandler(project, task2, reviewCol, employeeId, pub2, cycle2)
            .Handle(new MoveTaskCommand(task2.Id, reviewCol.Id, 0), CancellationToken.None);
        Assert.True(res2.IsSuccess);
        pub2.Verify(p => p.Publish(
            It.Is<TaskSubmittedForReviewEvent>(e => e.TaskId == task2.Id && e.ReviewCycleId == cycle2),
            It.IsAny<CancellationToken>()), Times.Once);
        pub2.Verify(p => p.Publish(It.IsAny<TaskMovedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Reopen_DoneToInProgress_PublishesTaskReopenedEvent_AndNoTaskMoved()
    {
        var pmId = Guid.NewGuid();
        var (project, board, _, inProgCol, _, doneCol) = SetupBoard(pmId);
        var task = TaskItem.Create(project.Id, board.Id, doneCol.Id, "Task Done", "", TaskType.Task, TaskPriority.Medium, pmId, null, null).Value!;
        task.ChangeStatus(TaskStatusEnum.Done);

        var pub = new Mock<IPublisher>();
        var res = await BuildMoveHandler(project, task, inProgCol, pmId, pub)
            .Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);

        Assert.True(res.IsSuccess);
        pub.Verify(p => p.Publish(
            It.Is<TaskReopenedEvent>(e => e.TaskId == task.Id && e.ReopenedByUserId == pmId),
            It.IsAny<CancellationToken>()), Times.Once);
        pub.Verify(p => p.Publish(It.IsAny<TaskMovedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SubmitReviewHandler_NotifiesOnlyPm_SkipsWhenPmSubmits_AndDeduplicatesPerCycle()
    {
        var pmId = Guid.NewGuid();
        var empId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var boardId = Guid.NewGuid();
        var cycle1 = Guid.NewGuid();
        var cycle2 = Guid.NewGuid();

        var sentKeys = new HashSet<string>();
        var notifService = new Mock<INotificationService>();
        notifService.Setup(s => s.SendToUsersAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>(), It.IsAny<NotificationPriority>(),
                It.IsAny<Guid>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
                It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string, NotificationType, NotificationPriority, Guid, IEnumerable<Guid>, Guid?, Guid?, Guid?, Guid?, Guid?, string?, string?, bool, CancellationToken>(
                (_, _, _, _, _, _, _, _, _, _, _, _, dedupKey, _, _) =>
                {
                    if (!string.IsNullOrWhiteSpace(dedupKey))
                        sentKeys.Add(dedupKey);
                })
            .Returns(Task.CompletedTask);

        var resolver = new Mock<ITaskNotificationRecipientResolver>();
        resolver.Setup(r => r.ResolveProjectManagerUserIdAsync(taskId, empId, It.IsAny<CancellationToken>())).ReturnsAsync(pmId);
        resolver.Setup(r => r.ResolveProjectManagerUserIdAsync(taskId, pmId, It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);

        var activities = new List<ActivityLog>();
        var activityRepo = new Mock<IActivityLogRepository>();
        activityRepo.Setup(r => r.GetByTaskIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => activities.ToList());

        var handler = new TaskAssignmentNotificationHandler(
            notifService.Object, resolver.Object,
            new Mock<ITaskItemRepository>().Object, new Mock<IProjectRepository>().Object,
            new Mock<ILogger<TaskAssignmentNotificationHandler>>().Object,
            activityRepo.Object);

        // 1. Employee gửi Review lần 1 (round R0) -> gửi đúng PM kèm deduplicationKey R0
        await handler.Handle(new TaskSubmittedForReviewEvent(taskId, projectId, boardId, "Task R1", empId, cycle1), CancellationToken.None);
        // 2. Tự kéo ra kéo vào Review liên tục (chưa bị Reject) trong cùng khung 10 phút -> tạo CÙNG deduplicationKey R0 để chống spam PM
        await handler.Handle(new TaskSubmittedForReviewEvent(taskId, projectId, boardId, "Task R1", empId, cycle2), CancellationToken.None);
        Assert.Single(sentKeys);
        Assert.Contains(sentKeys, k => k.StartsWith($"TASK:{taskId}:SUBMIT_REVIEW:R0:", StringComparison.Ordinal));

        // 3. PM bấm Từ chối (ghi nhận ActivityType.TaskRejected) -> Assignee sửa và gửi duyệt lại NGAY trong cùng khung 10 phút:
        //    BẮT BUỘC tạo deduplicationKey mới (R1) để PM nhận được thông báo gửi lại!
        activities.Add(ActivityLog.Create(pmId, null, ActivityType.TaskRejected, taskId, "Yêu cầu chỉnh sửa", "Lý do").Value!);
        await handler.Handle(new TaskSubmittedForReviewEvent(taskId, projectId, boardId, "Task R1", empId, Guid.NewGuid()), CancellationToken.None);
        Assert.Equal(2, sentKeys.Count);
        Assert.Contains(sentKeys, k => k.StartsWith($"TASK:{taskId}:SUBMIT_REVIEW:R1:", StringComparison.Ordinal));

        // 4. Lại tự kéo ra kéo vào ở vòng R1 (assignee tự rút chỉ ghi TaskMoved, không ghi TaskReviewWithdrawn) -> vẫn không gửi trùng key R1
        activities.Add(ActivityLog.Create(empId, null, ActivityType.TaskMoved, taskId, "Đã rút công việc khỏi Chờ duyệt", "Review -> InProgress").Value!);
        await handler.Handle(new TaskSubmittedForReviewEvent(taskId, projectId, boardId, "Task R1", empId, Guid.NewGuid()), CancellationToken.None);
        Assert.Equal(2, sentKeys.Count);

        // 5. PM tự kéo thẻ khỏi Chờ duyệt không bấm Từ chối (ghi ActivityType.TaskReviewWithdrawn) ->
        //    Assignee gửi duyệt lại NGAY trong cùng khung 10 phút -> tạo key mới R2, PM BẮT BUỘC nhận được thông báo!
        activities.Add(ActivityLog.Create(pmId, null, ActivityType.TaskReviewWithdrawn, taskId, "Đã rút công việc khỏi Chờ duyệt", "Review -> InProgress").Value!);
        await handler.Handle(new TaskSubmittedForReviewEvent(taskId, projectId, boardId, "Task R1", empId, Guid.NewGuid()), CancellationToken.None);
        Assert.Equal(3, sentKeys.Count);
        Assert.Contains(sentKeys, k => k.StartsWith($"TASK:{taskId}:SUBMIT_REVIEW:R2:", StringComparison.Ordinal));

        // 6. PM tự gửi Review -> không tự gửi thông báo cho chính PM
        notifService.Invocations.Clear();
        await handler.Handle(new TaskSubmittedForReviewEvent(taskId, projectId, boardId, "Task R1", pmId, Guid.NewGuid()), CancellationToken.None);
        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>(), It.IsAny<NotificationPriority>(),
            It.IsAny<Guid>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task WithdrawFromReview_NotifiesAssigneeWhenOtherUserMoves_AndSkipsSelf()
    {
        var pmId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var boardId = Guid.NewGuid();

        var notifService = new Mock<INotificationService>();
        var resolver = new Mock<ITaskNotificationRecipientResolver>();
        // PM kéo ra -> báo cho assignee
        resolver.Setup(r => r.ResolveActiveAssigneesAsync(taskId, pmId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { assigneeId });
        // Assignee tự kéo ra -> không tự báo cho mình
        resolver.Setup(r => r.ResolveActiveAssigneesAsync(taskId, assigneeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        var handler = new TaskAssignmentNotificationHandler(
            notifService.Object, resolver.Object,
            new Mock<ITaskItemRepository>().Object, new Mock<IProjectRepository>().Object,
            new Mock<ILogger<TaskAssignmentNotificationHandler>>().Object);

        await handler.Handle(new TaskWithdrawnFromReviewEvent(taskId, projectId, boardId, "Task A", "Đang thực hiện", pmId), CancellationToken.None);
        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.Is<string>(c => c.Contains("Đang thực hiện")),
            NotificationType.Task, NotificationPriority.Normal, pmId,
            It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { assigneeId })),
            taskId, null, null, projectId, boardId, "TASK_REVIEW_WITHDRAWN", null, true,
            It.IsAny<CancellationToken>()), Times.Once);

        notifService.Invocations.Clear();
        await handler.Handle(new TaskWithdrawnFromReviewEvent(taskId, projectId, boardId, "Task A", "Đang thực hiện", assigneeId), CancellationToken.None);
        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>(), It.IsAny<NotificationPriority>(),
            It.IsAny<Guid>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TaskReopenedHandler_NotifiesOnlyActiveAssignees_AndPolicyClassifiesNewCodesAlwaysInApp()
    {
        var pmId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var boardId = Guid.NewGuid();

        var notifService = new Mock<INotificationService>();
        var resolver = new Mock<ITaskNotificationRecipientResolver>();
        resolver.Setup(r => r.ResolveActiveAssigneesAsync(taskId, pmId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { assigneeId });

        var handler = new TaskAssignmentNotificationHandler(
            notifService.Object, resolver.Object,
            new Mock<ITaskItemRepository>().Object, new Mock<IProjectRepository>().Object,
            new Mock<ILogger<TaskAssignmentNotificationHandler>>().Object);

        await handler.Handle(new TaskReopenedEvent(taskId, projectId, boardId, "Task Reopen", pmId), CancellationToken.None);

        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), NotificationType.Task, NotificationPriority.High,
            pmId, It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { assigneeId })),
            taskId, null, null, projectId, boardId, "TASK_REOPENED", null, true,
            It.IsAny<CancellationToken>()), Times.Once);

        // NotificationSettingPolicy: 2 mã mới luôn bật In-App kể cả khi tắt Project/Reminder/Mention
        var allOff = NotificationSetting.Create(assigneeId);
        allOff.Update(email: false, push: false, sms: false, reminder: false, project: false, mention: false);
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(allOff, "TASK_SUBMITTED_FOR_REVIEW", NotificationType.Task));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(allOff, "TASK_REOPENED", NotificationType.Task));
    }

    [Fact]
    public async Task TaskNotificationRecipientResolver_InMemory_ScopesSubmitToPmAndDecisionsToAssigneesOnly()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_p3_resolver_{Guid.NewGuid():N}")
            .Options;

        await using var db = new ApplicationDbContext(
            opts, new Mock<IMediator>().Object, new Mock<ILogger<ApplicationDbContext>>().Object, new Mock<ICurrentUser>().Object);

        var pmA = Guid.NewGuid();
        var pmB = Guid.NewGuid();
        var assignee = Guid.NewGuid();
        var reporter = Guid.NewGuid();
        var watcher = Guid.NewGuid();
        var deptId = Guid.NewGuid();
        var posId = Guid.NewGuid();

        db.EmployeeProfiles.AddRange(
            EmployeeProfile.Create(pmA, "PM1", "PM A", "pma@t.local", deptId, posId).Value!,
            EmployeeProfile.Create(pmB, "PM2", "PM B", "pmb@t.local", deptId, posId).Value!,
            EmployeeProfile.Create(assignee, "EMP1", "Assignee", "emp1@t.local", deptId, posId).Value!,
            EmployeeProfile.Create(reporter, "EMP2", "Reporter", "emp2@t.local", deptId, posId).Value!,
            EmployeeProfile.Create(watcher, "EMP3", "Watcher", "emp3@t.local", deptId, posId).Value!);

        var projA = Project.Create("PA", "Proj A", "", deptId, pmA, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(10), ProjectPriority.Medium).Value!;
        projA.Start();
        db.Projects.Add(projA);
        db.ProjectMembers.AddRange(
            ProjectMember.Create(projA.Id, pmA, ProjectMemberRole.ProjectManager).Value!,
            ProjectMember.Create(projA.Id, assignee).Value!,
            ProjectMember.Create(projA.Id, reporter).Value!,
            ProjectMember.Create(projA.Id, watcher).Value!);

        var task = TaskItem.Create(projA.Id, Guid.NewGuid(), Guid.NewGuid(), "Task Scope", "", TaskType.Task, TaskPriority.Medium, reporter, null, null).Value!;
        task.AddAssignee(assignee, reporter);
        db.TaskItems.Add(task);
        db.TaskWatchers.Add(TaskWatcher.Create(task.Id, watcher, reporter).Value!);
        await db.SaveChangesAsync();

        var resolver = new TaskNotificationRecipientResolver(db);

        // Submit Review -> chỉ PM A (không có PM B, không có Reporter, không có Watcher)
        var resolvedPm = await resolver.ResolveProjectManagerUserIdAsync(task.Id, assignee);
        Assert.Equal(pmA, resolvedPm);
        Assert.NotEqual(pmB, resolvedPm);

        // Approve/Reject/Reopen -> chỉ Assignee (không có Reporter, không có Watcher, không có PM)
        var resolvedAssignees = await resolver.ResolveActiveAssigneesAsync(task.Id, pmA);
        Assert.Single(resolvedAssignees);
        Assert.Contains(assignee, resolvedAssignees);
        Assert.DoesNotContain(reporter, resolvedAssignees);
        Assert.DoesNotContain(watcher, resolvedAssignees);
    }
}
