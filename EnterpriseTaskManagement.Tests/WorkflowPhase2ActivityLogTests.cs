using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.ReviewApproval.ApproveTaskReview;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.ReviewApproval.RejectTaskReview;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
using Microsoft.Extensions.Options;
using Moq;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

public sealed class WorkflowPhase2ActivityLogTests
{
    private static (Project project, KanbanBoard board, KanbanColumn todoCol, KanbanColumn inProgCol, KanbanColumn reviewCol, KanbanColumn doneCol) SetupBoard(Guid managerId)
    {
        var project = Project.Create("P2", "Project Phase2", "Desc", Guid.NewGuid(), managerId, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;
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
        Mock<IActivityTrail> activityMock)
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

        return new MoveTaskCommandHandler(
            taskRepo.Object, checklistRepo.Object, depRepo.Object, projRepo.Object, access.Object, wip.Object,
            new Mock<IAuditTrail>().Object, activityMock.Object, colRepo.Object, new Mock<IUnitOfWork>().Object,
            currentUser.Object, new Mock<IPublisher>().Object, Options.Create(new TaskRulesOptions()));
    }

    [Fact]
    public async Task ApproveTaskReview_RecordsSingleTaskApprovedActivity_NoDuplicateTaskMoved()
    {
        var pmId = Guid.NewGuid();
        var (project, board, _, _, reviewCol, doneCol) = SetupBoard(pmId);
        var task = TaskItem.Create(project.Id, board.Id, reviewCol.Id, "Task Approve", "", TaskType.Task, TaskPriority.Medium, pmId, null, null).Value!;
        task.ChangeStatus(TaskStatusEnum.Review);

        var activityMock = new Mock<IActivityTrail>();
        var moveHandler = BuildMoveHandler(project, task, doneCol, pmId, activityMock);

        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<MoveTaskCommand>(), It.IsAny<CancellationToken>()))
            .Returns((MoveTaskCommand cmd, CancellationToken ct) => moveHandler.Handle(cmd, ct));

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(c => c.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanColumn> { reviewCol, doneCol });
        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(pmId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var approveHandler = new ApproveTaskReviewCommandHandler(
            taskRepo.Object, colRepo.Object, projRepo.Object, currentUser.Object,
            new Mock<IAuditTrail>().Object, activityMock.Object, mediator.Object, new Mock<IUnitOfWork>().Object);

        var res = await approveHandler.Handle(new ApproveTaskReviewCommand(task.Id), CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Equal(TaskStatusEnum.Done, task.Status);
        activityMock.Verify(a => a.RecordAsync(ActivityType.TaskApproved, task.Id, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
        activityMock.Verify(a => a.RecordAsync(ActivityType.TaskMoved, task.Id, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RejectTaskReview_RecordsSingleTaskRejectedActivityWithReason_NoDuplicateTaskMoved()
    {
        var pmId = Guid.NewGuid();
        var (project, board, _, inProgCol, reviewCol, _) = SetupBoard(pmId);
        var task = TaskItem.Create(project.Id, board.Id, reviewCol.Id, "Task Reject", "", TaskType.Task, TaskPriority.Medium, pmId, null, null).Value!;
        task.ChangeStatus(TaskStatusEnum.Review);

        var activityMock = new Mock<IActivityTrail>();
        var moveHandler = BuildMoveHandler(project, task, inProgCol, pmId, activityMock);

        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<MoveTaskCommand>(), It.IsAny<CancellationToken>()))
            .Returns((MoveTaskCommand cmd, CancellationToken ct) => moveHandler.Handle(cmd, ct));

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(c => c.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanColumn> { inProgCol, reviewCol });
        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(pmId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);
        var resolver = new Mock<ITaskNotificationRecipientResolver>();
        resolver.Setup(r => r.ResolveActiveAssigneesAsync(task.Id, pmId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Guid>());

        var rejectHandler = new RejectTaskReviewCommandHandler(
            taskRepo.Object, colRepo.Object, projRepo.Object, currentUser.Object,
            new Mock<IAuditTrail>().Object, activityMock.Object, mediator.Object,
            resolver.Object, new Mock<INotificationService>().Object, new Mock<IUnitOfWork>().Object);

        const string reason = "Thiếu kiểm thử đầu vào biên";
        var res = await rejectHandler.Handle(new RejectTaskReviewCommand(task.Id, reason), CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Equal(TaskStatusEnum.InProgress, task.Status);
        activityMock.Verify(a => a.RecordAsync(
            ActivityType.TaskRejected, task.Id, It.IsAny<string>(),
            It.Is<string?>(desc => desc != null && desc.Contains(reason)),
            It.IsAny<CancellationToken>()), Times.Once);
        activityMock.Verify(a => a.RecordAsync(ActivityType.TaskMoved, task.Id, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReopenAndTodoInProgressMove_EachRecordsSingleActivityLog()
    {
        var pmId = Guid.NewGuid();
        var (project, board, todoCol, inProgCol, _, doneCol) = SetupBoard(pmId);

        // 1. Reopen Done -> InProgress ghi đúng 1 ActivityLog
        var doneTask = TaskItem.Create(project.Id, board.Id, doneCol.Id, "Task Done", "", TaskType.Task, TaskPriority.Medium, pmId, null, null).Value!;
        doneTask.ChangeStatus(TaskStatusEnum.Done);
        var reopenActivity = new Mock<IActivityTrail>();
        var reopenRes = await BuildMoveHandler(project, doneTask, inProgCol, pmId, reopenActivity)
            .Handle(new MoveTaskCommand(doneTask.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(reopenRes.IsSuccess);
        reopenActivity.Verify(a => a.RecordAsync(
            ActivityType.TaskMoved, doneTask.Id,
            It.Is<string>(t => t.Contains("Reopen", StringComparison.OrdinalIgnoreCase)),
            It.Is<string?>(d => d != null && d.Contains("Done") && d.Contains("InProgress")),
            It.IsAny<CancellationToken>()), Times.Once);

        // 2. Todo -> InProgress vẫn ghi đúng 1 ActivityLog TaskMoved
        var todoTask = TaskItem.Create(project.Id, board.Id, todoCol.Id, "Task Todo", "", TaskType.Task, TaskPriority.Medium, pmId, null, null).Value!;
        var moveActivity = new Mock<IActivityTrail>();
        var moveRes = await BuildMoveHandler(project, todoTask, inProgCol, pmId, moveActivity)
            .Handle(new MoveTaskCommand(todoTask.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(moveRes.IsSuccess);
        moveActivity.Verify(a => a.RecordAsync(ActivityType.TaskMoved, todoTask.Id, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
